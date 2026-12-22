import express from 'express';
import http from 'http';
import { WebSocketServer } from 'ws';
import path from 'path';
import { fileURLToPath } from 'url';
const root=path.dirname(fileURLToPath(import.meta.url)); const app=express(); const publicDir = path.join(root, 'public');
app.use((req, res, next) => {
  if (req.path !== '/training' || !['GET', 'HEAD'].includes(req.method)) return next();
  // The trailing slash keeps relative asset paths inside the training route.
  res.redirect(308, `/training/${req.url.slice(req.path.length)}`);
});
app.get('/training/',(_req,res)=>res.sendFile(path.join(publicDir,'court.html')));
app.use('/training', express.static(publicDir));
app.use(express.static(publicDir));
const server=http.createServer(app); const wss=new WebSocketServer({server}); const rooms=new Map();
app.get('/api/health',(_req,res)=>res.json({ok:true,service:'volleyball-trainer',version:'0.1.0'}));
app.get('/api/config',(_req,res)=>res.json({modes:['receive','set','attack'],transports:['websocket','webrtc'],pose:'mediapipe'}));
wss.on('connection',ws=>{let room;ws.on('message',raw=>{let m;try{m=JSON.parse(raw)}catch{return ws.send(JSON.stringify({type:'error',message:'invalid_json'}))}room=m.room||room;if(!room)return;if(!rooms.has(room))rooms.set(room,new Set());rooms.get(room).add(ws);for(const p of rooms.get(room))if(p!==ws&&p.readyState===1)p.send(JSON.stringify({...m,serverTime:Date.now()}))});ws.on('close',()=>{if(!room)return;const peers=rooms.get(room);peers?.delete(ws);if(peers?.size===0)rooms.delete(room)})});
server.listen(3000,'0.0.0.0',()=>console.log('Open http://localhost:3000'));
