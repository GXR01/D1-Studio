const fs=require('fs'), net=require('net'), crypto=require('crypto'), {spawn}=require('child_process');
const id=crypto.randomBytes(16).toString('hex');
const host=spawn('Packages/com.d1.codex/Tools~/D1CodexHost.exe',[String(process.pid),id],{windowsHide:true});
let socket,ready=false,seq=0,counter=0;
const waiting=new Map();
const finish=(status)=>{if(socket?.writable)socket.write("STOP\n");setTimeout(()=>process.exit(status),600)};
host.on('exit', code=>{if(!ready){console.log("host exited",code);process.exit(1)}});
const delay=(ms)=>new Promise(ok=>setTimeout(ok,ms));
function connect(){
  return new Promise(resolve=>{
    let connected=false;
    const s=net.createConnection('\\\\.\\pipe\\D1-'+id,()=>{
      connected=true;socket=s;
      require('readline').createInterface({input:s}).on('line',l=>{
        let n=Number(l.split('\t')[0]),msg=JSON.parse(l.slice(l.indexOf('\t')+1));s.write('ACK '+n+'\n');
        if(n<=seq)return;
        seq=n;
        if(msg.method==='d1/status') console.log(msg.message);
        if(waiting.has(msg.id)){waiting.get(msg.id)(msg);waiting.delete(msg.id)}
      });
      resolve();
    });s.on("error",()=>{if(!connected)setTimeout(()=>connect().then(resolve),400)});
  });
}
function rpc(method,params={}){
  return new Promise((ok,fail)=>{let id=++counter;waiting.set(id,v=>v.error?fail(new Error(v.error.message)):ok(v.result));socket.write(JSON.stringify({id,method,params})+'\n')});
}
setTimeout(()=>{console.log('timeout');finish(1)},70000);
(async()=>{
  await connect();ready=true;
  await rpc('initialize',{clientInfo:{name:"d1_unity",title:'D1',version:'1.0.0'},capabilities:{experimentalApi:true}});
  socket.write('{"method":"initialized"}\n');
  console.log('login',(await rpc('account/read')).account?.type);
  console.log('models',(await rpc("model/list")).data.length);
  const listing=rpc('thread/list',{cwd:process.cwd(),limit:10,sourceKinds:['cli','vscode','appServer']});
  socket.pause();await delay(400);socket.destroy();await delay(500);await connect();
  console.log('after reload', (await listing).data.length);
  const {thread}=await rpc("thread/start",{cwd:process.cwd(),ephemeral:true,sandbox:'read-only'});
  console.log("cwd",thread.cwd);
  console.log('MCP',(await rpc('mcpServerStatus/list',{threadId:thread.id})).data.map(x=>[x.name,x.tools&&Object.keys(x.tools).length]));
  if(process.argv[2]){
    const tool=(tool,args)=>rpc("mcpServer/tool/call",{threadId:thread.id,server:"unityMCP",tool,arguments:args});
    const root=process.cwd().replace(/\\/g,'/');
    const instance=root.split('/').pop()+'@'+crypto.createHash('sha1').update(root+'/Assets').digest('hex').slice(0,16);
    const link=await tool('set_active_instance',{instance});
    console.log('bound',JSON.stringify(link).includes(instance),JSON.stringify(link).slice(0,200));
    if(!JSON.stringify(link).includes(instance))throw Error('Wrong project');
    const scene=await tool('manage_scene',{action:'get_active'});
    console.log('active scene',JSON.stringify(scene).slice(0,320));
    if (scene.isError) throw Error('MCP scene unavailable');
    if (process.argv[2]==='roundtrip' && root.endsWith('/.d1local/Check')){
      const path='Assets/D1SceneProbe.scene';
      for(const action of ['create','save','open']){
        const msg=await tool('execute_custom_tool',{tool_name:'d1_scene',parameters:{action,path}});
        console.log(action,JSON.stringify(msg).slice(0,320));
        if(msg.isError)throw Error('MCP custom tool failed');
      }
    }
  }
  finish(0);
})().catch(e=>{console.error(e.message);finish(1)});
