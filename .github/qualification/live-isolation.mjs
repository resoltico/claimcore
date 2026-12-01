import assert from "node:assert/strict";
import { createHash, randomBytes } from "node:crypto";
import { readFileSync, unlinkSync, writeFileSync } from "node:fs";
import { request } from "node:https";
import { spawn, execFileSync } from "node:child_process";
import { promisify } from "node:util";
import { execFile } from "node:child_process";
import { setTimeout as sleep } from "node:timers/promises";
import { createRequire } from "node:module";
import { resolve } from "node:path";
const { chromium } = createRequire(resolve("web/package.json"))("playwright");

const exec = promisify(execFile);
const root = process.cwd();
const run = process.env.ISOLATION_RUN;
assert.ok(run);
const cfg = run + "/config";
const origin = new URL("https://localhost:28457");
const issuer = new URL("https://identity.localhost:29457/realms/claimcore");
const ca = readFileSync(cfg + "/ca.pem");
const contract = readFileSync(root + "/contracts/client.ts", "utf8").match(/consumerContractIdentity = "([0-9a-f]{64})"/)[1];
const realm = JSON.parse(readFileSync(run + "/realm.private"));
const service = realm.clients.find((client) => client.clientId === "claimcore-service");
const secretFile = cfg + "/qualification-client.secret";
writeFileSync(secretFile, service.secret + "\n", { mode: 0o600 });
const dc = ["compose", "--env-file", cfg + "/compose.env", "--env-file", run + "/streaming.env",
  "-f", "deployment/compose.yaml", "-f", "deployment/streaming/compose.yaml", "-f", "deployment/streaming/qualification.compose.yaml"];
const docker = (...args) => execFileSync("docker", [...dc, ...args], { cwd: root, timeout: 30000 }).toString().trim();
const endpoint = (name) => new URL(name, origin);
const lookup = (_hostname, options, done) => options.all ? done(null, [{address:"127.0.0.1", family:4}]) : done(null, "127.0.0.1", 4);

function https(url, {method = "GET", headers = {}, body, limit = 9000} = {}) {
  const started = performance.now();
  return new Promise((resolve, reject) => {
    const req = request(url, {method, ca, lookup, headers, servername:url.hostname}, (res) => {
      const data = [];
      res.on("data", (chunk) => data.push(chunk));
      res.on("error", reject);
      res.on("end", () => {
        resolve({status: res.statusCode, headers: res.headers, data: Buffer.concat(data), ms: Math.round(performance.now()-started)});
      });
    });
    req.setTimeout(limit, () => req.destroy(new Error("probe deadline")));
    req.on("error", reject);
    req.end(body);
  });
}

function note(name, observed) {
  console.log(JSON.stringify({name,...observed}));
}

const safeError = (error) => ({
  type:error?.name,
  code:typeof error?.code==="string"&&/^[A-Z_]{1,36}$/.test(error.code)?error.code:null,
  line:String(error?.stack??"").split("\n").find(line=>line.includes("live-isolation.mjs"))?.match(/live-isolation\.mjs:(\d+)/)?.[1]??null
});

const summary = (reply) => {
  const record = {status:reply.status, ms:reply.ms};
  if (String(reply.headers["content-type"]).startsWith("application/json") && reply.data.length) {
    const decoded = JSON.parse(reply.data);
    if (decoded.hostFailure) Object.assign(record, decoded.hostFailure);
    if (decoded.outcome) record.outcome = decoded.outcome.kind;
  }
  return record;
};

async function health() {
  const names = ["live", "ready", "primary", "recovery", "identity"];
  return Object.fromEntries(await Promise.all(names.map(async (name) => [name, summary(await https(endpoint("/health/"+name), {limit:1900}))])));
}

async function settleHealth(expect, max = 180000) {
  const until = performance.now() + max;
  do {
    const state = await health().catch(() => null);
    if (state && Object.entries(expect).every(([name, status]) => state[name].status === status)) return state;
    await sleep(500);
  } while (performance.now() < until);
  throw new Error("health did not meet the declared state");
}

async function pause(name, action) {
  const id = docker("ps", "-q", name);
  execFileSync("docker", ["pause", id], {timeout:30000});
  try { return await action(); }
  finally { execFileSync("docker", ["unpause", id], {timeout:30000}); }
}

const freshBearer = async () => {
  const result = await https(new URL(issuer.pathname + "/protocol/openid-connect/token", issuer), {
    method:"POST", headers:{"Content-Type":"application/x-www-form-urlencoded"},
    body:new URLSearchParams({grant_type:"client_credentials",client_id:service.clientId,client_secret:service.secret}).toString()
  });
  assert.equal(result.status, 200);
  return JSON.parse(result.data).access_token;
};

async function apiContext(token) {
  const result = await https(endpoint("/api/context"), {
    method:"POST", body:"{}", limit:15000,
    headers:{"ClaimCore-Contract":contract,"Authorization":"Bearer "+token,"Content-Type":"application/json","Content-Length":"2"}
  });
  return summary(result);
}

async function cli() {
  const environment = {
    ...process.env,
    XDG_CONFIG_HOME: cfg + "/cli",
    XDG_STATE_HOME: cfg + "/cli-state",
    CLAIMCORE_CLI_AUTH_MODE:"automation",
    CLAIMCORE_OIDC_CLIENT_ID:service.clientId,
    CLAIMCORE_OIDC_CLIENT_SECRET_FILE:secretFile,
  };
  const time = performance.now();
  const executable = root + "/artifacts/bin/ClaimCore.Cli/release/claimcore.dll";
  try {
    if (process.env.QUALIFICATION_CLI) {
      await exec(process.env.QUALIFICATION_CLI, ["context","--format","json"], {env:environment,timeout:35000});
    } else {
      await exec("dotnet", [executable,"context","--format","json"], {env:environment,timeout:35000});
    }
    return { exit:0, ms:Math.round(performance.now()-time) };
  } catch (error) {
    return { exit:typeof error.code === "number" ? error.code : "probe_failed", ms:Math.round(performance.now()-time) };
  }
}

const browser = await chromium.launch({args:["--no-proxy-server","--host-resolver-rules=MAP identity.localhost 127.0.0.1, MAP localhost 127.0.0.1"]});
try {
  note("baseline_health", await settleHealth({ready:200,identity:200}));
  const edgeRefusal = await https(endpoint("/health/live"), {headers:{Host:"foreign.invalid","X-Forwarded-Host":origin.host}});
  assert.equal(edgeRefusal.status,403);
  note("wrong_host", summary(edgeRefusal));
  const tooLarge = await https(endpoint("/api/attachment.upload"), {method:"POST",headers:{"Content-Length":"26284573"}});
  assert.equal(tooLarge.status,413);
  note("oversize_edge",summary(tooLarge));
  const earlier = "e4fcab8adecab9ff767c56963699943d187ba4a21e0f3c5d3d44a6be29f19a0b";
  assert.notEqual(earlier,contract);
  const mismatch = await https(endpoint("/api/session"), {headers:{"ClaimCore-Contract":earlier}});
  assert.equal(mismatch.status,409);
  assert.equal(mismatch.headers["claimcore-host-contract"],contract);
  note("unsupported_contract",summary(mismatch));
  const bearer = await freshBearer();
  const api = await apiContext(bearer);
  assert.equal(api.status,200);
  note("api_baseline",api);
  const localCli = await cli();
  assert.equal(localCli.exit,0);
  note("cli_baseline",localCli);

  const web = await browser.newContext({ignoreHTTPSErrors:true});
  const page = await web.newPage();
  await page.goto(endpoint("/auth/login").toString(), {waitUntil:"domcontentloaded",timeout:35000});
  const loginPageURL=new URL(page.url());
  note("browser_login_navigation",{provider:loginPageURL.origin===issuer.origin,authEndpoint:loginPageURL.pathname.includes("/protocol/openid-connect/")});
  await page.locator("input[name=username], #username").first().fill("owner",{timeout:25000});
  await page.locator("input[name=password]").fill(readFileSync(cfg+"/owner-login.password","utf8").trim());
  await page.locator("input[type=submit], button[type=submit]").first().click();
  await page.waitForURL((url) => url.origin===origin.origin && !url.pathname.startsWith("/signin-"), {timeout:25000});
  const webApi = async () => {
    const answer=await web.request.get(endpoint("/api/session").toString(),{headers:{"ClaimCore-Contract":contract},timeout:15000});
    const result=await answer.json();
    return {status:answer.status(), code:result.hostFailure?.code, phase:result.hostFailure?.phase, authenticated:result.outcome?.data?.authenticated};
  };
  const initial=await webApi();
  assert.equal(initial.authenticated,true);
  note("web_baseline",initial);

  const sessionReply = await web.request.get(endpoint("/api/session").toString(), {
    headers:{"ClaimCore-Contract":contract}
  });
  const sessionData = (await sessionReply.json()).outcome.data;
  const ownerHeaders = {
    "ClaimCore-Contract": contract,
    "Origin": origin.origin,
    "X-ClaimCore-Antiforgery": sessionData.antiforgeryToken
  };
  const ownerContext = await web.request.post(endpoint("/api/context").toString(), {headers:ownerHeaders,data:{}});
  assert.equal(ownerContext.status(),200);
  const ownerData=(await ownerContext.json()).outcome.data;
  const installation=ownerData.requester.installationId;
  assert.ok(installation);
  async function csv() {
    const response=await web.request.post(endpoint("/api/export").toString(), {
      headers:{...ownerHeaders,"ClaimCore-Installation":installation},
      data:{query:"case.list",selection:{text:"SYNTHETIC-QUALIFICATION"}},
      timeout:12000
    });
    if(response.status()!==200) {
      const failure=(await response.json()).hostFailure;
      return {status:response.status(),code:failure?.code,phase:failure?.phase};
    }
    const header=response.headers();
    const bytes=await response.body();
    return {status:200,identity:header["content-encoding"]==="identity",
      exactLength:Number(header["content-length"])===bytes.length,
      installation:header["claimcore-installation"]===installation};
  }
  const exportResult=await csv();
  assert.deepEqual(exportResult,{status:200,identity:true,exactLength:true,installation:true});
  note("streaming_csv",exportResult);

  const generatedOperation = () => {
    const bytes = randomBytes(16);
    bytes.writeUIntBE(Date.now(), 0, 6);
    bytes[6] = 0x70 | (bytes[6] & 15);
    bytes[8] = 0x80 | (bytes[8] & 63);
    const hex = bytes.toString("hex");
    return [hex.slice(0,8),hex.slice(8,12),hex.slice(12,16),hex.slice(16,20),hex.slice(20)].join("-");
  };
  const cookie = (await web.cookies(origin.origin)).map(({name,value}) => name+"="+value).join("; ");
  const protectedHeaders={...ownerHeaders,"ClaimCore-Installation":installation, Cookie:cookie};
  const post = (route,data,timeout=30000) => web.request.post(endpoint("/api/"+route).toString(), {
    headers:protectedHeaders, data, timeout
  });
  const resultBody = async (response, expected) => {
    const value=(await response.json()).outcome;
    if(value?.kind!==expected) {
      const code=value?.rejection?.code??value?.fault?.code??null;
      note("unexpected_application_reply",{status:response.status(),kind:value?.kind??null,code});
    }
    assert.equal(value?.kind,expected);
    return value.data;
  };
  const open = {
    task:"case.open",operationId:generatedOperation(),binding:{kind:"CASE",expectedRevision:0},
    inputs:{"field:policyNumber":"SYNTHETIC-QUALIFICATION-LIMIT",
      "field:receivedDate":new Date().toISOString().slice(0,10),
      "field:incidentDescription":"Synthetic qualification case."}
  };
  await resultBody(await post("operation.preview",open),"REVIEWED");
  const opened=await resultBody(await post("operation.execute",open),"ACCEPTED");
  const target={kind:"ID",caseId:opened.subject.caseId};

  try {
  const maximumFileBytes=26214400;
  const bytes=Buffer.alloc(maximumFileBytes,0x71);
  const digest=createHash("sha256").update(bytes).digest("hex");
  const operationId=generatedOperation();
  const manifest={task:"attachment.add",operationId,binding:{kind:"ATTACHMENT",target},
    inputs:{"input:attachmentName":"synthetic-limit.txt","input:attachmentLength":String(maximumFileBytes),"input:attachmentDigest":digest}};
  await resultBody(await post("operation.preview",manifest),"REVIEWED");
  const boundary="claimcore-synthetic-capacity";
  const prefix=Buffer.from(
    "--"+boundary+"\r\nContent-Disposition: form-data; name=\"manifest\"; filename=\"manifest.json\"\r\nContent-Type: application/json\r\n\r\n"+
    JSON.stringify(manifest)+"\r\n--"+boundary+"\r\nContent-Disposition: form-data; name=\"file\"; filename=\"payload.bin\"\r\nContent-Type: application/octet-stream\r\n\r\n");
  const suffix=Buffer.from("\r\n--"+boundary+"--\r\n");
  const uploadHeaders={...protectedHeaders,"Content-Type":"multipart/form-data; boundary="+boundary,
    "Content-Length":String(prefix.length+bytes.length+suffix.length)};
  const started=performance.now();
  let sink;
  const uploaded = new Promise((resolve,reject) => {
    sink=request(endpoint("/api/attachment.upload"), {method:"POST", headers:uploadHeaders, ca, lookup,servername:origin.hostname}, response => {
      const chunks=[];
      response.on("data",chunk=>chunks.push(chunk));
      response.on("end",()=>resolve({status:response.statusCode,body:JSON.parse(Buffer.concat(chunks))}));
      response.on("error",reject);
    });
    sink.on("error",reject);
    sink.setTimeout(80000,()=>sink.destroy(new Error("upload timeout")));
  });
  // Keep the rejection observable while the client is still writing.
  uploaded.catch(()=>{});
  sink.write(prefix);
  await sleep(900);
  const concurrentUpload=await https(endpoint("/api/attachment.upload"),{
    method:"POST",headers:{...uploadHeaders,"Content-Length":String(prefix.length)},body:prefix
  });
  const uploadControl=await apiContext(bearer);
  note("upload_in_progress",{second:concurrentUpload.status,api:uploadControl.status});
  for(let offset=0;offset<bytes.length;offset+=128*1024) {
    if(!sink.write(bytes.subarray(offset,offset+128*1024))) {
      await new Promise((resolve,reject)=>{sink.once("drain",resolve);sink.once("error",reject);});
    }
    await sleep(65);
  }
  sink.end(suffix);
  const exact=await uploaded;
  note("exact_limit_upload",{status:exact.status,outcome:exact.body.outcome?.kind??null,bytes:maximumFileBytes,elapsedMs:Math.round(performance.now()-started)});
  assert.equal(exact.status,200);
  assert.equal(exact.body.outcome?.kind,"ACCEPTED");
  assert.equal(concurrentUpload.status,429);
  assert.equal(uploadControl.status,200);

  const selection=JSON.stringify({target,attachmentId:operationId});
  const downloadHeaders={...protectedHeaders,"Content-Type":"application/json","Content-Length":String(Buffer.byteLength(selection))};
  const slowDownload=await new Promise((resolve,reject)=>{
    const req=request(endpoint("/api/attachment.download"),{method:"POST",headers:downloadHeaders,ca,lookup,servername:origin.hostname},resolve);
    req.on("error",reject);
    req.setTimeout(10000,()=>req.destroy(new Error("download timeout")));
    req.end(selection);
  });
  slowDownload.on("error",()=>{});
  assert.equal(slowDownload.statusCode,200);
  let progress=0;
  const readSlow=setInterval(()=>{const chunk=slowDownload.read(1024);if(chunk)progress+=chunk.length;},50);
  let competition;
  try {
    await sleep(1200);
    competition=await https(endpoint("/api/attachment.download"),{
      method:"POST",headers:downloadHeaders,body:selection,limit:5000
    });
    note("download_in_progress",{second:competition.status,bytesConsumed:progress,complete:false});
  } finally {
    clearInterval(readSlow);
    slowDownload.destroy();
  }
  assert.equal(competition.status,429);
  let recoveredDownload;
  for(let trial=0;trial<8;trial++){
    recoveredDownload=await https(endpoint("/api/attachment.download"),{
      method:"POST",headers:downloadHeaders,body:selection,limit:15000
    });
    if(recoveredDownload.status===200)break;
    await sleep(250);
  }
  assert.equal(recoveredDownload.status,200);
  assert.equal(recoveredDownload.data.length,maximumFileBytes);
  assert.equal(createHash("sha256").update(recoveredDownload.data).digest("hex"),digest);
  note("download_permit_reused",{status:200,exactLength:true,digestMatches:true});

  const noteText="🟢".repeat(1950);
  const datasetStarted=performance.now();
  for(let i=0;i<420;i++){
    const response=await post("operation.execute",{
      task:"note.add",operationId:generatedOperation(),binding:{kind:"NOTE",target},
      inputs:{"input:noteText":noteText}
    });
    const kind=(await response.json()).outcome?.kind;
    if(kind!=="ACCEPTED") {
      note("csv_seeding_failed",{status:response.status(),kind:kind??null,count:i});
      assert.equal(kind,"ACCEPTED");
    }
  }
  note("csv_seeded",{notes:420,elapsedMs:Math.round(performance.now()-datasetStarted)});
  // Limit the disposable Web-to-edge path. The edge and host retain their
  // shipped response deadlines, buffering settings and admission budgets.
  function network(pid,...args) {
    return execFileSync("sudo",["nsenter","--target",pid,"--net",...args],{timeout:10000}).toString().trim();
  }
  const webPid=execFileSync("docker",["inspect",docker("ps","-q","web"),"--format","{{.State.Pid}}"],{encoding:"utf8",timeout:10000}).trim();
  const proxyIp=execFileSync("docker",["inspect",docker("ps","-q","proxy"),"--format","{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}"],{encoding:"utf8",timeout:10000}).trim();
  assert.match(webPid,/^[1-9]\d*$/);
  assert.match(proxyIp,/^\d{1,3}(\.\d{1,3}){3}$/);
  const [{dev}]=JSON.parse(network(webPid,"ip","-j","route","get",proxyIp));
  assert.match(dev,/^eth\d+$/);
  const writeBuffer="net.ipv4.tcp_wmem";
  const original=network(webPid,"sysctl","-n",writeBuffer);
  let shaped=false;
  try {
  network(webPid,"sysctl","-w",writeBuffer+"=4096 32768 65536");
  network(webPid,"tc","qdisc","replace","dev",dev,"root","handle","1:","prio");
  shaped=true;
  network(webPid,"tc","qdisc","add","dev",dev,"parent","1:3","handle","30:","tbf","rate","400kbit","burst","32kb","latency","150ms");
  network(webPid,"tc","filter","add","dev",dev,"protocol","ip","parent","1:","prio","1","u32",
    "match","ip","dst",proxyIp+"/32","match","ip","sport","5443","0xffff","flowid","1:3");
  network(webPid,"tc","filter","add","dev",dev,"protocol","all","parent","1:","prio","2","u32",
    "match","u32","0","0","flowid","1:1");
  const csvSelection=JSON.stringify({query:"case.timeline",selection:{target}});
  const csvHeaders={...protectedHeaders,"Content-Type":"application/json","Content-Length":String(Buffer.byteLength(csvSelection))};
  const slow=await new Promise((resolve,reject)=>{
    const req=request(endpoint("/api/export"),{method:"POST",headers:csvHeaders,ca,lookup,servername:origin.hostname,agent:false},resolve);
    req.on("error",reject);
    req.setTimeout(50000,()=>req.destroy(new Error("CSV probe timeout")));
    req.end(csvSelection);
  });
  assert.equal(slow.statusCode,200);
  const declared=Number(slow.headers["content-length"]);
  const csvType=String(slow.headers["content-type"]).startsWith("text/csv");
  note("csv_probe_headers",{status:slow.statusCode,csv:csvType,declaredBytes:Number.isFinite(declared)?declared:null});
  assert.ok(csvType&&declared>3000000&&declared<=4194304);
  const csvStart=performance.now();
  let passed=0;
  let incomplete=false;
  const ended=new Promise(resolve=>{
    slow.once("end",()=>resolve());
    slow.once("aborted",()=>{incomplete=true;resolve();});
    slow.once("error",()=>{incomplete=true;resolve();});
  });
  const slowProgress=setInterval(()=>{const chunk=slow.read(8192); if(chunk)passed+=chunk.length;},250);
  try {
    await sleep(900);
    const extra=await https(endpoint("/api/export"),{method:"POST",headers:csvHeaders,body:csvSelection,limit:5000});
    const control=await apiContext(bearer);
    note("csv_egress_saturated",{samePrincipal:extra.status,ordinaryApi:control.status,declaredBytes:declared});
    assert.equal(extra.status,429);
    assert.equal(control.status,200);
    await sleep(30500);
    const progressed=passed;
    assert.ok(progressed>0&&progressed<declared);
    clearInterval(slowProgress);
    slow.on("data",chunk=>passed+=chunk.length);
    slow.resume();
    await Promise.race([ended,sleep(8000)]);
    const receivedMs=Math.round(performance.now()-csvStart);
    assert.equal(incomplete,true);
    assert.ok(passed<declared);

    let hostAbort;
    const waitForCleanup=performance.now()+5000;
    do {
      hostAbort=records(docker("logs","--no-color","--no-log-prefix","web")).findLast(record=>
        record.endpoint==="export"&&record.interruption==="TransferDeadline");
      if (!hostAbort) await sleep(100);
    } while(!hostAbort&&performance.now()<waitForCleanup);
    assert.ok(hostAbort);
    note("csv_host_abort",{reason:hostAbort.interruption,cleanupCompleted:true,requestMs:Math.round(hostAbort.durationMs)});

    network(webPid,"tc","qdisc","del","dev",dev,"root");
    shaped=false;
    let reused;
    const reuseStart=performance.now();
    for(let i=0;i<8;i++){
      reused=await https(endpoint("/api/export"),{method:"POST",headers:csvHeaders,body:csvSelection,limit:15000});
      if(reused.status===200)break;
      await sleep(250);
    }
    note("csv_deadline",{incomplete,progressedBeforeDrain:progressed,bytesConsumed:passed,declaredBytes:declared,
      observedMs:receivedMs,reuse:reused.status,reuseProbeMs:Math.round(performance.now()-reuseStart),
      completeRetry:reused.data.length===declared});
    assert.equal(reused.status,200);
    assert.equal(reused.data.length,declared);
  } finally {
    clearInterval(slowProgress);
    slow.destroy();
  }
  } finally {
    try { if(shaped) network(webPid,"tc","qdisc","del","dev",dev,"root"); }
    finally { network(webPid,"sysctl","-w",writeBuffer+"="+original); }
  }
  } catch(error) {
    note("transfer_cut_failed",safeError(error));
    process.exitCode=1;
  }

  await pause("witness", async () => {
    note("witness_paused", await settleHealth({ready:503,live:200,primary:200,recovery:503},20000));
    const [remote, client, session, exportDuringPause] = await Promise.all([apiContext(bearer),cli(),webApi(),csv()]);
    assert.equal(remote.code,"WITNESS_UNAVAILABLE");
    assert.equal(remote.phase,"NOT_STARTED");
    assert.equal(client.exit,3);
    assert.equal(session.authenticated,true);
    assert.equal(exportDuringPause.code,"WITNESS_UNAVAILABLE");
    note("witness_clients",{remote,client,session,export:exportDuringPause});
  });
  note("witness_recovered", await settleHealth({ready:200,recovery:200},25000));

  await pause("postgres", async () => {
    note("primary_paused", await settleHealth({ready:503,live:200,primary:503,recovery:200},25000));
    const doc = await https(endpoint("/cases"));
    assert.equal(doc.status,200);
    note("primary_document",summary(doc));
  });
  note("primary_recovered", await settleHealth({ready:200,primary:200},30000));
  const recovered=await webApi();
  assert.equal(recovered.authenticated,true);
  note("original_session_recovered",recovered);

  const lock=spawn("docker",[...dc,"exec","-T","-u","postgres","postgres","psql","-U","postgres","-d","claimcore","-qAt","-c","BEGIN; LOCK TABLE claimcore.sessions IN ACCESS EXCLUSIVE MODE; SELECT pg_sleep(11);"],{cwd:root,stdio:"ignore"});
  try {
    await sleep(1500);
    const active=Promise.all([webApi(),webApi()]);
    await sleep(500);
    const shell=await page.goto(endpoint("/cases").toString(),{waitUntil:"domcontentloaded",timeout:10000});
    assert.equal(shell.status(),200);
    const interrupted=await active;
    assert.ok(interrupted.some((item)=>item.code==="SESSION_STORE_UNAVAILABLE"));
    assert.equal(new URL(page.url()).origin,origin.origin);
    note("ticket_lock",{shell:shell.status(),interrupted});
  } finally { await new Promise((resolve)=>lock.exitCode!==null ? resolve() : lock.once("exit",resolve)); }
  assert.equal((await webApi()).authenticated,true);

  await pause("identity",async()=>{
    note("issuer_paused", await settleHealth({live:200,ready:200,identity:503},20000));
    const login=await https(endpoint("/auth/login"),{limit:18000});
    const observed=summary(login);
    assert.equal(observed.code,"IDENTITY_PROVIDER_UNAVAILABLE");
    assert.equal((await webApi()).authenticated,true);
    note("issuer_login",observed);
  });
  note("issuer_recovered", await settleHealth({identity:200,ready:200},30000));

  const collector = () => fetch("http://127.0.0.1:29467/metrics",{signal:AbortSignal.timeout(2000)}).then(r=>r.text());
  let metrics="";
  for(let trial=0;trial<8&&!metrics.includes("claimcore");trial++){
    await health();
    await sleep(1600);
    metrics=await collector().catch(()=>"");
  }
  assert.ok(metrics.includes("claimcore"));
  note("collector_received",{claimcore:true});
  docker("stop","collector");
  try { assert.equal((await apiContext(bearer)).status,200); note("collector_stopped",{api:200}); }
  finally { docker("start","collector"); }

  const query = (...args) => ["exec","-T","-u","postgres","postgres","psql","-U","postgres","-d","claimcore","-XqAt","-v","ON_ERROR_STOP=1",...args];
  const sql = (statement) => docker(...query("-c",statement));
  const until = async (probe,timeout=5000) => {
    const expiry=performance.now()+timeout;
    do {
      if (await probe()) return;
      await sleep(100);
    } while (performance.now()<expiry);
    throw new Error("observation did not arrive");
  };
  const idOfWeb = () => docker("ps","-aq","web");
  const signalWeb = (id, signal) =>
    exec("docker",["kill","--signal",signal,id],{timeout:10000});
  const restart = async () => {
    docker("start","web");
    return settleHealth({ready:200,identity:200},45000);
  };
  const providerWaiting = () => sql(
    "SELECT EXISTS(SELECT FROM pg_stat_activity WHERE usename='claimcore_runtime' AND wait_event_type='Lock' AND query LIKE 'SELECT sequence,entry_hash,observed_at FROM claimcore.lock_ledger_head%')"
  )==="t";
  async function withPendingWrite(cut) {
    const writer=spawn("docker",[...dc,...query()],{cwd:root,stdio:["pipe","pipe","ignore"]});
    let locked=false;
    writer.stdout.on("data",chunk=>{if(chunk.toString().includes("head-held"))locked=true;});
    writer.stdin.on("error",()=>{});
    let pending;
    try {
      writer.stdin.write("BEGIN; SELECT sequence FROM claimcore.ledger_head WHERE singleton FOR UPDATE; SELECT 'head-held';\n");
      await until(()=>locked);
      const submission={...open,operationId:generatedOperation()};
      pending=post("operation.execute",submission,48000).then(reply=>({reply}),error=>({error}));
      await until(providerWaiting,3500);
      await cut(submission.operationId,pending,()=>writer.stdin.end("COMMIT;\n"));
    } finally {
      if(!writer.stdin.destroyed&&!writer.stdin.writableEnded)writer.stdin.end("ROLLBACK;\n");
      await new Promise(resolve=>writer.exitCode!==null?resolve():writer.once("exit",resolve));
    }
  }

  try {
    await withPendingWrite(async(operation,pending,commit)=>{
      const webId=idOfWeb();
      const stop=exec("docker",[...dc,"stop","web"],{timeout:45000});
      stop.catch(()=>{});
      await sleep(550);
      commit();
      const result=await pending;
      assert.ok(result.reply);
      await resultBody(result.reply,"ACCEPTED");
      await stop;
      const exit=execFileSync("docker",["inspect",webId,"--format","{{.State.ExitCode}}"],{encoding:"utf8",timeout:10000}).trim();
      assert.equal(exit,"0");
      const running=execFileSync("docker",["inspect",webId,"--format","{{.State.Running}}"],{encoding:"utf8",timeout:10000}).trim();
      assert.equal(running,"false");
      await restart();
      await resultBody(await post("operation.get",{operationId:operation}),"ACCEPTED");
      note("admitted_normal_compose_stop",{providerWaitObserved:true,exit:0,delivery:"ACCEPTED",settlement:"ACCEPTED"});
    });

    await withPendingWrite(async(operation,pending,commit)=>{
      await signalWeb(idOfWeb(),"KILL");
      commit();
      const result=await pending;
      assert.equal(result.reply?.status(),502);
      await restart();
      await resultBody(await post("operation.get",{operationId:operation}),"PENDING");
      note("admitted_forced_stop",{providerWaitObserved:true,edge:502,settlement:"PENDING"});
    });

    await withPendingWrite(async(operation,pending,commit)=>{
      const webId=idOfWeb();
      await signalWeb(webId,"STOP");
      try {
        const result=await pending;
        assert.equal(result.reply?.status(),504);
      } finally {
        await signalWeb(webId,"CONT");
        commit();
      }
      const edgeFailure=records(docker("logs","--no-color","--no-log-prefix","proxy")).findLast(record=>record.status===504);
      assert.ok(edgeFailure?.edgeRequestId);
      await until(()=>records(docker("logs","--no-color","--no-log-prefix","web"))
        .some(record=>record.edgeRequestId===edgeFailure.edgeRequestId&&record.operationId===operation));
      note("upstream_gateway_correlation",{edge:504,providerWaitObserved:true,exactTrustedId:true});
    });
  } catch(error) {
    note("settlement_cut_failed",safeError(error));
    process.exitCode=1;
    if(docker("ps","-q","web")==="") await restart();
  }

  try {
    const actorId=ownerData.requester.actorId;
    const profile=await resultBody(await post("people.grants",{actorId,limit:1}),"SUCCEEDED");
    const mutate=async(task,binding,inputs)=>resultBody(await post("operation.execute",{
      task,operationId:generatedOperation(),binding,inputs
    }),"ACCEPTED");
    await mutate("people.setProfile",{kind:"PEOPLE",actorId,expectedRevision:profile.revision},{
      "input:profile.displayName":"Synthetic qualification owner",
      "input:profile.digestEmail":"synthetic@example.invalid"
    });
    await mutate("work.update",{kind:"WORK",target,expectedRevision:0},{"field:responsibleActor":actorId});
    await mutate("reminder.create",{kind:"REMINDER",target},{
      "input:reminderAction":"Synthetic deadline",
      "input:reminderDueDate":ownerData.requester.businessDate,
      "input:kind":"DEADLINE"
    });
    const relayAcks=()=>docker("logs","--no-color","--no-log-prefix","relay")
      .split("\n").filter(line=>line==="acknowledgement").length;
    const before=relayAcks();
    const fault=run+"/relay/fault";
    writeFileSync(fault,"hold-acknowledgement\n",{mode:0o644});
    try {
      docker("stop","web");
      await restart();
      await until(()=>relayAcks()===before+1,15000);
      const ackObserved=performance.now();
      const duringAck=await apiContext(await freshBearer());
      assert.equal(duringAck.status,200);
      await sleep(2200);
      writeFileSync(fault,"close-acknowledgement\n");
      const heldMs=Math.round(performance.now()-ackObserved);
      await until(()=>sql("SELECT count(*) FROM claimcore.digest_runs WHERE outcome='UNKNOWN'")==="1",20000);
      const priorSamples=records(docker("logs","--no-color","--no-log-prefix","web")).filter(record=>record.kind==="digest_runs").length;
      docker("stop","web");
      await restart();
      await until(()=>records(docker("logs","--no-color","--no-log-prefix","web")).filter(record=>record.kind==="digest_runs").length>priorSamples,12000);
      assert.equal(relayAcks(),before+1);
      assert.equal(sql("SELECT count(*) FROM claimcore.digest_runs WHERE outcome='UNKNOWN'"),"1");
      note("smtp_no_resend",{finalAcknowledgementsLost:1,heldMs,apiDuringHold:duringAck.status,durable:"UNKNOWN",secondSweep:true,resent:false});
    } finally {
      unlinkSync(fault);
    }
  } catch(error) {
    note("relay_cut_failed",safeError(error));
    process.exitCode=1;
  }
  assert.equal((await webApi()).authenticated,true);
  const hostLogs=docker("logs","--no-color","--no-log-prefix","web");
  const edgeLogs=docker("logs","--no-color","--no-log-prefix","proxy");
  const canaries=[readFileSync(run+"/correlation/edge.key","utf8").trim(),service.secret, readFileSync(cfg+"/owner-login.password","utf8").trim(),readFileSync(cfg+"/web/client.secret","utf8").trim(),bearer];
  assert.ok(canaries.every(secret=>secret.length>0&&!hostLogs.includes(secret)&&!edgeLogs.includes(secret)));
  note("secret_canaries",{checked:canaries.length,matches:0});
  function records(log) {
    return log.split("\n").flatMap(line=>{try {return [JSON.parse(line)];} catch {return [];}});
  }
  const ids=new Set(records(hostLogs).map(record=>record.edgeRequestId).filter(Boolean));
  assert.ok(records(edgeLogs).some(record=>ids.has(record.edgeRequestId)));
  note("trusted_edge_correlation",{match:true});
} catch(error) {
  console.error(JSON.stringify({failure:safeError(error)}));
  process.exitCode=1;
} finally {
  await browser.close();
}
