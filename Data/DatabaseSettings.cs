namespace MyProject.Data;

/// <summary>
/// 数据库连接和表信息集中配置。
/// 后续刷新、排序、配置栏都从这里取库名、表名、主键字段，避免多处硬编码。
/// </summary>
public static class DatabaseSettings
{
    public const string Server = "127.0.0.1"; // MySQL 地址
    public const int Port = 3306;             // MySQL 端口
    public const string Database = "injection"; // 数据库名
    public const string TableName = "cellinfo"; // 数据表名
    public const string User = "root";          // 数据库用户
    public const string Password = "w3306";     // 数据库密码
    public const string KeyColumn = "Id";       // 自增主键字段名，默认按它倒序取最新数据

    /// <summary>
    /// MySqlConnector 使用的连接字符串。
    /// CharSet 用 utf8mb4，保证中文注释和中文数据正常读取。
    /// </summary>
    public static string ConnectionString =>
        $"Server={Server};Port={Port};Database={Database};User ID={User};Password={Password};CharSet=utf8mb4;Connection Timeout=5;";
}