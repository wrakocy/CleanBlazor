namespace Wrak.CleanBlazor.Web.Components.Pages.Shared;

public partial class PageHeader
{
    [Parameter] public Color Color { get; set; } = Color.Default;
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public List<BreadcrumbItem>? BreadcrumbItems { get; set; }
    [Parameter] public RenderFragment? Actions { get; set; }
}
