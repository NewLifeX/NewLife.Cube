using System;
using System.Collections.Generic;
using System.ComponentModel;
using NewLife.Cube;
using NewLife.Web;
using XCode;
using Xunit;

namespace XUnitTest;

/// <summary>列表动态模型测试。控制器返回的任意 IEnumerable 在进入视图前必须物化为公开列表</summary>
public class ListDataMaterializationTests
{
    [BindTable("ListDataMaterializationTestEntity", "列表动态模型测试实体", ConnName = "Test")]
    private class ListDataMaterializationTestEntity : Entity<ListDataMaterializationTestEntity>
    {
        private Int32 _Id;
        /// <summary>编号</summary>
        [DisplayName("编号")]
        [DataObjectField(true, true, false, 0)]
        public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

        private String? _Name;
        /// <summary>名称</summary>
        [DisplayName("名称")]
        [DataObjectField(false, false, true, 50)]
        public String? Name { get => _Name; set { if (_Name != value) { _Name = value; OnPropertyChanged("Name"); } } }
    }

    private class SingleElementController : ReadOnlyEntityController<ListDataMaterializationTestEntity>
    {
        // 模拟业务控制器返回集合表达式：目标类型为 IEnumerable<T> 时，编译器生成内部只读单元素列表
        protected override IEnumerable<ListDataMaterializationTestEntity> SearchData(Pager p) => [new ListDataMaterializationTestEntity { Id = 1, Name = "A" }];

        public IEnumerable<ListDataMaterializationTestEntity> GetSearchData(Pager p, Boolean needCount, out Boolean hasNext)
            => SearchData(p, needCount, out hasNext);
    }

    [Fact(DisplayName = "列表查询启用总数时物化为公开 List，兼容动态视图计数")]
    public void SearchData_WithTotalCount_MaterializesEnumerable()
    {
        // 构造函数在 OrderByKey 开启时会查询 Meta.Count，测试环境无该表，临时关闭避免 DB 依赖
        var old = PageSetting.Global.OrderByKey;
        try
        {
            PageSetting.Global.OrderByKey = false;

            var controller = new SingleElementController();
            var pager = new Pager();

            var data = controller.GetSearchData(pager, true, out var hasNext);

            var list = Assert.IsType<List<ListDataMaterializationTestEntity>>(data);
            Assert.Single(list);
            Assert.Equal("A", list[0].Name);
            Assert.False(hasNext);
            Assert.True(pager.RetrieveTotalCount);
        }
        finally
        {
            PageSetting.Global.OrderByKey = old;
        }
    }
}
