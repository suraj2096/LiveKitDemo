//// With Ingress 
const express = require("express");
const cors = require("cors");
const { IngressClient, IngressInput, AccessToken } = require("livekit-server-sdk");

const app = express();
app.use(cors());

const LIVEKIT_URL = "http://localhost:7880";
const API_KEY = "devkey";
const API_SECRET = "supersecretkey123456789012345";

const ingressClient = new IngressClient(
  LIVEKIT_URL,
  API_KEY,
  API_SECRET
);

//
// ✅ TOKEN ENDPOINT (Viewer needs this)
//
app.get("/getToken", async (req, res) => {
  const { identity, room } = req.query;

  if (!identity || !room) {
    return res.status(400).json({ error: "identity and room required" });
  }

  const at = new AccessToken(API_KEY, API_SECRET);

  at.identity = identity;

  at.addGrant({
    roomJoin: true,
    room: room,
    canPublish: false,
    canSubscribe: true,
  });

  // 🔥 VERY IMPORTANT — await it
  const jwt = await at.toJwt();

  console.log("JWT TYPE:", typeof jwt);
  console.log("JWT VALUE:", jwt);

  res.json({ token: jwt });
});

//
// ✅ INGRESS ENDPOINT (.NET calls this)
//
app.get("/createIngress", async (req, res) => {
  const { room } = req.query;

  try {
    const ingress = await ingressClient.createIngress(
      IngressInput.RTMP_INPUT,
      {
        name: "screen-stream",
        roomName: room,
        participantIdentity: `ingress-${room}`,
        participantName: "Screen Publisher"
      }
    );

    res.json({
      rtmpUrl: ingress.url,
      streamKey: ingress.streamKey,
    });

  } catch (err) {
    console.error("Ingress error:", err);
    res.status(500).json({ error: err.message });
  }
});

app.use(express.static(__dirname));
app.listen(3000, () => {
  console.log("Server running on http://localhost:3000");
});






