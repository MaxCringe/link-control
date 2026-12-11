/**
 * Link Control relay — Cloudflare Worker + one Durable Object per room.
 *
 * The relay is blind: it forwards opaque binary E2EE frames between one host
 * and up to two clients. It never parses ciphertext, never touches storage and
 * never owns a timer, so the room hibernates between frames.
 */

const HOST_CLOSE_HOST_LEFT = 4001;
const HOST_CLOSE_REPLACED = 4002;
const HOST_CLOSE_ROOM_FULL = 4003;
const MAX_CLIENTS = 2;

function json(body, status) {
  return new Response(JSON.stringify(body), {
    status: status || 200,
    headers: {
      "content-type": "application/json; charset=utf-8",
      "access-control-allow-origin": "*",
      "cache-control": "no-store",
    },
  });
}

function roleOf(ws) {
  const meta = ws.deserializeAttachment();
  return meta && meta.role === "host" ? "host" : "client";
}

export class RelayRoom {
  constructor(ctx, env) {
    this.ctx = ctx;
    this.env = env;
  }

  async fetch(request) {
    if ((request.headers.get("Upgrade") || "").toLowerCase() !== "websocket") {
      return json({ ok: false, error: "upgrade_required" }, 426);
    }

    const url = new URL(request.url);
    const role = url.searchParams.get("role") === "host" ? "host" : "client";

    const pair = new WebSocketPair();
    const server = pair[1];
    // Hibernation-safe accept + role survives eviction via the attachment.
    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ role });

    const peers = this.ctx.getWebSockets();
    for (const peer of peers) {
      if (peer === server) continue;
      const peerRole = roleOf(peer);
      if (role === "host" && peerRole === "host") {
        try { peer.close(HOST_CLOSE_REPLACED, "replaced"); } catch (e) { /* gone */ }
      } else if (role === "client" && peerRole === "client") {
        const clients = peers.filter((p) => p !== server && roleOf(p) === "client");
        if (clients.length > MAX_CLIENTS - 1) {
          try { clients[0].close(HOST_CLOSE_ROOM_FULL, "room_full"); } catch (e) { /* gone */ }
        }
      }
    }

    return new Response(null, { status: 101, webSocket: pair[0] });
  }

  webSocketMessage(ws, message) {
    const role = roleOf(ws);
    const peers = this.ctx.getWebSockets();
    for (const peer of peers) {
      if (peer === ws) continue;
      const peerRole = roleOf(peer);
      const wants = role === "host" ? peerRole === "client" : peerRole === "host";
      if (!wants) continue;
      try {
        peer.send(message);
      } catch (e) {
        // A dead socket is reaped by webSocketClose; nothing to persist.
      }
    }
  }

  webSocketClose(ws, code, reason) {
    const role = roleOf(ws);
    if (role !== "host") return;
    for (const peer of this.ctx.getWebSockets()) {
      if (peer === ws || roleOf(peer) !== "client") continue;
      try { peer.close(HOST_CLOSE_HOST_LEFT, "host_left"); } catch (e) { /* gone */ }
    }
  }

  webSocketError(ws, error) {
    this.webSocketClose(ws, HOST_CLOSE_HOST_LEFT, "error");
  }
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);

    if (request.method === "OPTIONS") {
      return new Response(null, {
        status: 204,
        headers: {
          "access-control-allow-origin": "*",
          "access-control-allow-headers": "*",
          "access-control-allow-methods": "GET,OPTIONS",
        },
      });
    }

    if (url.pathname === "/" || url.pathname === "/health") {
      return json({ ok: true, service: "link-control-relay" });
    }

    const match = url.pathname.match(/^\/ws\/([A-Za-z0-9._-]{1,64})$/);
    if (!match) return json({ ok: false, error: "not_found" }, 404);

    if ((request.headers.get("Upgrade") || "").toLowerCase() !== "websocket") {
      return json({ ok: false, error: "upgrade_required" }, 426);
    }

    const id = env.RELAY_ROOM.idFromName(match[1]);
    return env.RELAY_ROOM.get(id).fetch(request);
  },
};
