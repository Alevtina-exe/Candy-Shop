using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WEB_453502_OGIENKO.UI.Controllers;
using WEB_453502_OGIENKO.UI.Models;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Controllers;

public class HomeControllerTests
{
    [Fact]
    public void Index_SetsLabTitle()
    {
        var ctrl = new HomeController();

        var result = ctrl.Index();

        result.Should().BeOfType<ViewResult>();
        ctrl.ViewData["LabTitle"].Should().Be("Лабораторная работа 5");
    }

    [Fact]
    public void Index_PopulatesSelectListWith5Items()
    {
        var ctrl = new HomeController();

        ctrl.Index();

        var sl = ctrl.ViewBag.SelectList as SelectList;
        sl.Should().NotBeNull();
        sl!.Count().Should().Be(5);
        sl.First().Text.Should().Be("Значение 1");
        sl.Last().Text.Should().Be("Значение 5");
    }

    [Fact]
    public void Index_ItemsAreListDemo()
    {
        var ctrl = new HomeController();
        ctrl.Index();

        var sl = (SelectList)ctrl.ViewBag.SelectList!;
        sl.First().Value.Should().Be("1");
        sl.First().Text.Should().Be("Значение 1");
        sl.Last().Value.Should().Be("5");
        sl.Last().Text.Should().Be("Значение 5");
    }
}