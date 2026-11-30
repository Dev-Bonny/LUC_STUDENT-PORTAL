using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LUC.StudentPortal.Services;

public static class EnumOptions
{
    // Dropdown items for an enum, skipping the NotSet placeholder (value 0).
    public static List<SelectListItem> For<T>() where T : struct, Enum =>
        Enum.GetValues<T>()
            .Where(v => Convert.ToInt32(v) != 0)
            .Select(v => new SelectListItem(DisplayName(v), v.ToString()))
            .ToList();

    private static string DisplayName<T>(T value) where T : struct, Enum
    {
        var member = typeof(T).GetMember(value.ToString()).FirstOrDefault();
        var display = member?.GetCustomAttribute<DisplayAttribute>();
        return display?.GetName() ?? value.ToString();
    }
}