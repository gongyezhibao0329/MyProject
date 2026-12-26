using System.Data;
using MySqlConnector;

namespace MyProject.Data;

/// <summary>
/// cellinfo 表加载结果：DataTable 是数据，ColumnComments 是“字段名 -> 表头显示文本”的映射。
/// </summary>
public sealed record CellInfoLoadResult(
    DataTable Data,
    IReadOnlyDictionary<string, string> ColumnComments);

/// <summary>
/// cellinfo 表数据访问类：负责读取字段注释和最新数据。
/// 主窗体不直接拼 SQL，后续排序、行数配置都通过这个类扩展。
/// </summary>
public static class CellInfoRepository
{
    /// <summary>
    /// 加载 cellinfo 最新数据，并按字段注释生成表头映射。
    /// maxRows 当前固定传 200，后续由顶部配置栏传入。
    /// </summary>
    public static async Task<CellInfoLoadResult> LoadAsync(
        int maxRows,
        CancellationToken cancellationToken = default)
    {
        maxRows = Math.Clamp(maxRows, 1, 10000); // 防止外部传入非法行数

        using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); // 使用连接字符串创建连接
        await connection.OpenAsync(cancellationToken); // 异步打开，避免阻塞 UI

        Dictionary<string, string> comments = await LoadColumnCommentsAsync(connection, cancellationToken); // 先取字段注释
        DataTable data = await LoadDataAsync(connection, maxRows, cancellationToken); // 再取最新数据

        return new CellInfoLoadResult(data, comments); // 把数据和表头映射一起返回给主窗体
    }

    /// <summary>
    /// 从 information_schema.COLUMNS 读取字段名和字段注释。
    /// 注释为空时回退为字段名，保证表头不会空白。
    /// </summary>
    private static async Task<Dictionary<string, string>> LoadColumnCommentsAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // 字段名忽略大小写匹配

        const string sql = @"
            SELECT COLUMN_NAME, COLUMN_COMMENT
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table
            ORDER BY ORDINAL_POSITION;";

        using var command = new MySqlCommand(sql, connection); // 参数化查询，避免拼字符串
        command.Parameters.AddWithValue("@schema", DatabaseSettings.Database); // 当前数据库名
        command.Parameters.AddWithValue("@table", DatabaseSettings.TableName); // 当前表名

        using var reader = await command.ExecuteReaderAsync(cancellationToken); // 异步读取字段信息

        while (await reader.ReadAsync(cancellationToken))
        {
            string columnName = reader.GetString(0); // 字段名
            string comment = reader.IsDBNull(1) ? string.Empty : reader.GetString(1); // 字段注释

            result[columnName] = string.IsNullOrWhiteSpace(comment) ? columnName : comment; // 无注释时用字段名兜底
        }

        return result;
    }

    /// <summary>
    /// 查询 cellinfo 最新数据，默认按 Id 倒序取前 maxRows 条。
    /// 表名和主键字段来自 DatabaseSettings，LIMIT 使用已经校验过的整数。
    /// </summary>
    private static async Task<DataTable> LoadDataAsync(
        MySqlConnection connection,
        int maxRows,
        CancellationToken cancellationToken)
    {
        string sql = $@"
            SELECT *
            FROM `{DatabaseSettings.TableName}`
            ORDER BY `{DatabaseSettings.KeyColumn}` DESC
            LIMIT {maxRows};";

        using var command = new MySqlCommand(sql, connection); // 本轮排序和行数先固定，下一阶段接配置栏
        using var reader = await command.ExecuteReaderAsync(cancellationToken); // 异步执行查询

        var table = new DataTable(); // DataTable 承接查询结果，列名和类型自动来自数据库
        table.Load(reader); // 把 DataReader 内容装入 DataTable

        return table;
    }
}