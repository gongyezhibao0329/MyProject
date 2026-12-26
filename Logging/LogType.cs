using System;
using System.Collections.Generic;
using System.Text;

namespace MyProject.Logging
{
    public enum LogType
    {
        Product = 0,    // 正常日志：运行过程记录，写入 D:\ProductLog
        Exception = 1,  // 异常日志：程序捕获的异常，写入 D:\TryCatchLog
        Mes = 2         // MES 日志：接口调用报文，写入 D:\MesLog
    }
}
