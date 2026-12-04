using System.ComponentModel;

namespace NewLife.Cube.Models;

/// <summary>导入结果报告。用于向前端展示成功与失败行明细</summary>
public class ImportReport
{
    /// <summary>数据总行数（不含表头与空行）</summary>
    public Int32 Total { get; set; }

    /// <summary>成功导入行数</summary>
    public Int32 Success { get; set; }

    /// <summary>无效行数（全空行、非对象元素等被跳过的行）</summary>
    public Int32 Invalid { get; set; }

    /// <summary>失败行数</summary>
    public Int32 Failed { get; set; }

    /// <summary>失败明细</summary>
    public IList<ImportRowError> Errors { get; } = [];

    /// <summary>登记一条失败明细</summary>
    /// <param name="row">行号，从1开始；小于等于0表示批次级错误</param>
    /// <param name="message">错误说明</param>
    /// <param name="sheet">来源文件或数据集名称</param>
    public void AddError(Int32 row, String message, String sheet = null)
    {
        Errors.Add(new ImportRowError { Row = row, Message = message, Sheet = sheet });
        Failed = Errors.Count;
    }
}

/// <summary>导入失败行</summary>
public class ImportRowError
{
    /// <summary>行号，从1开始；小于等于0表示批次级错误</summary>
    public Int32 Row { get; set; }

    /// <summary>错误说明</summary>
    public String Message { get; set; }

    /// <summary>来源文件或数据集名称</summary>
    [Description("来源")]
    public String Sheet { get; set; }
}
