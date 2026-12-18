using MFAAvalonia.ViewModels.UsersControls;
using MFAAvalonia.Extensions.MaaFW;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Markdown.Avalonia.Html.Tests;

public class FormationOptionsTests
{
    [Fact]
    public void 编队槽位内外行间距应保持一致()
    {
        var view = File.ReadAllText(FindFormationEditorViewPath());

        Assert.Contains("Margin=\"0,4,0,0\"", view, StringComparison.Ordinal);
        Assert.Contains("RowSpacing=\"4\"", view, StringComparison.Ordinal);
    }

    [Fact]
    public void 编队刀名应使用可搜索的原生下拉框()
    {
        var view = File.ReadAllText(FindFormationEditorViewPath());

        Assert.Contains("extensions:ComboBoxExtensions.CanSearch=\"True\"", view, StringComparison.Ordinal);
        Assert.Contains("extensions:ComboBoxExtensions.SearchWatermark=\"搜索刀剑名\"", view, StringComparison.Ordinal);
        Assert.DoesNotContain("AutoCompleteBox", view, StringComparison.Ordinal);
    }

    [Fact]
    public void 马匹选项应包含图片中的全部马匹()
    {
        Assert.Equal(
            [
                "无", "王庭", "三国黑", "松风", "小云雀", "高楯黑", "花柑子", "青海波", "望月", "白毛", "鹿毛", "青毛",
                "绝影", "赤兔", "乌雉", "的卢", "汗血", "驿骝", "青骢", "汗血・新春", "赤兔・新春", "超影・新春",
                "踏雪乌骓", "爪黄飞电", "照夜玉狮子", "翻羽", "超光", "超影", "霜华", "牛牛号", "祝一号", "祝二号",
                "祝三号", "祝四号", "祝五号", "祝六号", "祝七号", "祝八号", "祝九号", "祝十号", "祝十一号"
            ],
            FormationOptions.HorseOptions);
    }

    [Fact]
    public void 宝物选项应包含无和七个宝物名称()
    {
        Assert.Equal(
            ["无", "曜变天目", "狮子螺钿鞍", "南蛮胴具足", "锷・月下梅树透图", "锷・双鹤图", "三所物・菊", "三所物・狮子"],
            FormationOptions.TreasureOptions);
    }

    [Fact]
    public void 宝物无选项应转换为空值()
    {
        Assert.Equal("", FormationOptions.ToOcrTreasureName("无"));
    }

    [Theory]
    [InlineData("曜变天目", "变天目")]
    [InlineData("狮子螺钿鞍", "狮子螺")]
    [InlineData("南蛮胴具足", "南蛮")]
    [InlineData("锷・月下梅树透图", "月下")]
    [InlineData("锷・双鹤图", "双鹤")]
    [InlineData("三所物・菊", "三所物菊")]
    [InlineData("三所物・狮子", "三所物狮")]
    public void 宝物显示名称应映射到OCR短词(string displayName, string ocrName)
    {
        Assert.Equal(ocrName, FormationOptions.ToOcrTreasureName(displayName));
    }

    [Fact]
    public void 宝物页面确认应序列化为OnlyRecOCR()
    {
        var node = new MaaNode
        {
            Name = "FormationTreasurePageConfirm",
            Recognition = "OCR",
            Expected = ["宝物"],
            OnlyRec = true,
            Roi = new List<int> { 860, 96, 49, 25 },
        };

        var json = node.ToJson();

        Assert.Contains("\"only_rec\": true", json);
        Assert.Contains("\"expected\"", json);
        Assert.Contains("宝物", json);
    }

    private static string FindFormationEditorViewPath()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var viewPath = Path.Combine(directory.FullName, "_src", "MFAAvalonia", "Views", "UserControls", "FormationEditorView.axaml");
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
                return viewPath;
        }

        throw new DirectoryNotFoundException("找不到 FormationEditorView.axaml 所在的仓库根目录。");
    }
}

public class HeldSwordOptionsTests
{
    private static MFAAvalonia.Models.HeldSwordRow Row(string name, long? level, string team = "未编队", bool kiwame = false)
        => new()
        {
            Serial = Guid.NewGuid().ToString("N"),
            Data = level.HasValue
                ? Newtonsoft.Json.Linq.JObject.Parse($"{{\"level\":{level}}}")
                : new Newtonsoft.Json.Linq.JObject(),
            Name = name,
            TeamFilter = team,
            IsKiwame = kiwame,
        };

    [Fact]
    public void 所持刀剑同名合并并标注最高等级把数与部队()
    {
        var items = FormationOptions.BuildHeldSwordOptions(
        [
            Row("五虎退", 14, "部队二"),
            Row("五虎退", 3),
            Row("三日月宗近", 99),
        ]);

        Assert.Equal(2, items.Length);
        var gokotai = items.Single(item => item.Name == "五虎退");
        Assert.Equal("五虎退 · Lv14 · 持有2把 · 部队二", gokotai.Display);
        Assert.Equal("三日月宗近 · Lv99", items.Single(item => item.Name == "三日月宗近").Display);
    }

    [Fact]
    public void 极化刀名去掉极后缀存纯刀名并标注极()
    {
        var items = FormationOptions.BuildHeldSwordOptions([Row("五虎退·极", 50, "部队一", kiwame: true)]);

        var item = Assert.Single(items);
        Assert.Equal("五虎退", item.Name);
        Assert.Equal("五虎退 · Lv50·极 · 部队一", item.Display);
    }

    [Fact]
    public void 等级缺失时只标刀名()
    {
        var items = FormationOptions.BuildHeldSwordOptions([Row("五虎退", null)]);

        Assert.Equal("五虎退", Assert.Single(items).Display);
    }
}
