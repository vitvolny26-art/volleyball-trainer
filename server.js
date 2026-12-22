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
const unityDir = path.join(publicDir, 'unity-webgl');
const unityPage = (_req,res)=>res.set('Cache-Control','public, max-age=0, must-revalidate').sendFile(path.join(unityDir,'index.html'));
const unityStatic = { setHeaders(res,file) {
  const types = {'.wasm.br':'application/wasm','.js.br':'application/javascript','.data.br':'application/octet-stream'};
  for (const [suffix,mime] of Object.entries(types)) if (file.endsWith(suffix)) { res.setHeader('Content-Type',mime);res.setHeader('Content-Encoding','br');res.setHeader('Cache-Control','public, max-age=31536000, immutable'); }
} };
app.get(['/training/','/training/court.html'],unityPage);
app.use('/training/Build', express.static(path.join(unityDir,'Build'),unityStatic));
app.use('/training/TemplateData', express.static(path.join(unityDir,'TemplateData')));
app.use('/unity-webgl', express.static(unityDir,unityStatic));
app.use('/training', express.static(publicDir));
app.use(express.static(publicDir));
const server=http.createServer(app); const wss=new WebSocketServer({server}); const rooms=new Map();
app.get('/api/health',(_req,res)=>res.json({ok:true,service:'volleyball-trainer',version:'0.1.0'}));
app.get('/api/config',(_req,res)=>res.json({modes:['receive','set','attack'],transports:['websocket','webrtc'],pose:'mediapipe'}));
wss.on('connection',ws=>{let room;ws.on('message',raw=>{let m;try{m=JSON.parse(raw)}catch{return ws.send(JSON.stringify({type:'error',message:'invalid_json'}))}room=m.room||room;if(!room)return;if(!rooms.has(room))rooms.set(room,new Set());rooms.get(room).add(ws);for(const p of rooms.get(room))if(p!==ws&&p.readyState===1)p.send(JSON.stringify({...m,serverTime:Date.now()}))});ws.on('close',()=>{if(!room)return;const peers=rooms.get(room);peers?.delete(ws);if(peers?.size===0)rooms.delete(room)})});
server.listen(Number(process.env.PORT || 3000),process.env.HOST || '0.0.0.0',()=>console.log('Volleyball Trainer listening'));
