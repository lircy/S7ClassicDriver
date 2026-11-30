using System;
using System.Collections.Generic;
using S7ClassicDriver;

namespace TestS7ClassicDriver.Console
{
    /// <summary>
    /// 西门子 STEP7 经典协议 (S7comm) 驱动控制台演示：连接 → 加载离线符号表 → 浏览抽样 → 读抽样 → 断开。
    /// 只读演示，不写 PLC；写用法见 Main 末尾注释。
    ///
    /// 用法:
    ///   TestS7ClassicDriver.Console.exe &lt;host&gt; [s7pFile] [port=102] [cpu=S7300] [rack=0] [slot=2]
    /// 说明:
    ///   经典 S7comm 不支持在线取树，符号树来自 STEP7 经典工程 (*.s7p)，请尽量给 s7pFile 离线建树。
    ///   cpu 可选 S7200 / Logo0BA8 / S7200Smart / S7300 / S7400 / S71200 / S71500。
    /// </summary>
    static class Program
    {
        static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                System.Console.WriteLine("用法: TestS7ClassicDriver.Console.exe <host> [s7pFile] [port=102] [cpu=S7300] [rack=0] [slot=2]");
                System.Console.WriteLine("示例: TestS7ClassicDriver.Console.exe 192.168.0.1 project.s7p");
                System.Console.WriteLine("      TestS7ClassicDriver.Console.exe 192.168.0.1 project.s7p 102 S7300 0 2");
                return 0;
            }
            string host = args[0];
            string projectPath = args.Length > 1 ? args[1] : null;
            int port = args.Length > 2 ? int.Parse(args[2]) : 102;
            CpuType cpu = args.Length > 3 ? (CpuType)Enum.Parse(typeof(CpuType), args[3], true) : CpuType.S7300;
            short rack = args.Length > 4 ? short.Parse(args[4]) : (short)0;
            short slot = args.Length > 5 ? short.Parse(args[5]) : (short)2;

            var driver = new S7ClassicController();
            try
            {
                // 1. 连接 PLC (经典无凭据；按 CPU 型号 / 机架 / 槽号寻址)
                if (!driver.Connect(host, port, cpu, rack, slot))
                {
                    System.Console.WriteLine("连接失败: " + host + ":" + port + " (" + driver.LastErrorText + ")");
                    return 1;
                }
                System.Console.WriteLine("已连接 " + host + ":" + port + " cpu=" + cpu + " rack=" + rack + " slot=" + slot);

                // 2. 符号表：经典只支持离线工程 (*.s7p)，返回 0 成功；在线取树恒不支持
                if (projectPath != null)
                {
                    if (driver.LoadSymbolsFromFile(projectPath) != 0)
                    {
                        System.Console.WriteLine("离线符号表加载失败（详见驱动日志）: " + projectPath);
                        return 1;
                    }
                    System.Console.WriteLine("离线符号表已加载: " + projectPath);
                }
                else
                {
                    System.Console.WriteLine("未给工程文件；经典 S7comm 不支持在线取树，建议提供 *.s7p 离线建树。");
                }

                // 3. 浏览顶层符号组
                List<SymbolNode> groups = driver.Browse(null);
                System.Console.WriteLine("顶层符号组: " + groups.Count + " 个");
                for (int i = 0; i < groups.Count && i < 5; i++)
                    System.Console.WriteLine("  " + groups[i].Name + "  (" + groups[i].Datatype + ")");

                // 4. 读抽样：取前 8 个可读原子叶节点
                List<SymbolNode> leaves = driver.LoadAllSymbolicInfo();
                var names = new List<string>();
                foreach (SymbolNode leaf in leaves)
                {
                    if (names.Count >= 8) break;
                    if (leaf.IsContainer) continue;
                    if (leaf.Access == AccessRight.None) continue;
                    if (leaf.Datatype == VarType.UNDEFINED || leaf.Datatype == VarType.STRUCT ||
                        leaf.Datatype == VarType.ARRAY || leaf.Datatype == VarType.ROOT ||
                        leaf.Datatype == VarType.STRING || leaf.Datatype == VarType.WSTRING) continue;
                    names.Add(leaf.SymbolPath);
                }
                if (names.Count == 0)
                {
                    System.Console.WriteLine("无可读叶节点可供抽样。");
                    return 0;
                }
                List<PValue> values;
                if (driver.Read(names, out values))
                {
                    System.Console.WriteLine("读抽样 " + names.Count + " 个:");
                    for (int i = 0; i < names.Count; i++)
                        System.Console.WriteLine("  " + names[i] + " = " + values[i]);
                }
                else
                {
                    System.Console.WriteLine("读失败: " + driver.LastErrorText);
                }

                // 5. 写用法示例（默认不执行，避免改动用户 PLC）:
                //   driver.WriteByText("DB1.Start", "true");          // 文本写，按符号类型自动解析
                //   driver.Write("DB1.Speed", new ValueReal(12.5f));  // 类型化值写
                return 0;
            }
            finally
            {
                driver.Disconnect();   // 幂等；Dispose() 亦等价（经典语义：断开 + 释放离线符号源）
            }
        }
    }
}