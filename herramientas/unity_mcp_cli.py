# Minimal stdio client for unity-mcp, for agents without the MCP tools loaded (see docs/PROCESO_COORDINADOR.md).
# uv run -q --with mcp python -I unity_mcp_cli.py list [tool ...]
# uv run -q --with mcp python -I unity_mcp_cli.py call <tool> '<json>' [sleep <s>] [tests '<run_tests json>'] ...
import sys, json, asyncio
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client
UVX = r"C:\Users\brand\AppData\Local\Microsoft\WinGet\Packages\astral-sh.uv_Microsoft.Winget.Source_8wekyb3d8bbwe\uvx.exe"
async def main():
    p = StdioServerParameters(command=UVX, args=["--from", "mcpforunityserver==10.3.0", "mcp-for-unity"],
                              env={"DISABLE_TELEMETRY": "true", "UNITY_MCP_DISABLE_TELEMETRY": "true", **__import__("os").environ})
    async with stdio_client(p) as (r, w):
        async with ClientSession(r, w) as s:
            await s.initialize()
            if sys.argv[1] == "list":
                for t in (await s.list_tools()).tools:
                    if len(sys.argv) > 2 and t.name not in sys.argv[2:]: continue
                    print(t.name, json.dumps(t.input_schema.get("properties", {}))[:1500] if len(sys.argv) > 2 else "")
                return
            a = sys.argv[2:]
            for i in range(0, len(a), 2):
                if a[i] == "sleep": await asyncio.sleep(float(a[i+1])); continue
                if a[i] == "tests":
                    t0 = asyncio.get_event_loop().time()
                    r0 = await s.call_tool("run_tests", json.loads(a[i+1]))
                    txt = r0.content[0].text; print("[run_tests]", txt[:600])
                    jid = json.loads(txt).get("data", {}).get("job_id")
                    while jid:
                        rj = await s.call_tool("get_test_job", {"job_id": jid, "include_failed_tests": True, "wait_timeout": 60})
                        jt = rj.content[0].text; st = json.loads(jt).get("data", {}).get("status")
                        if st not in ("running", "pending", "queued"): print(f"[get_test_job {asyncio.get_event_loop().time()-t0:.0f}s]", jt[:2500]); break
                    continue
                res = await s.call_tool(a[i], json.loads(a[i+1]))
                for c in res.content:
                    print(f"[{a[i]}]", getattr(c, "text", type(c).__name__)[:3000])
asyncio.run(main())
