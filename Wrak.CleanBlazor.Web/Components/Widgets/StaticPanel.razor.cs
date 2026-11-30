namespace Wrak.CleanBlazor.Web.Components.Widgets;

public class StaticPanelBase : ComponentBase
{
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? Icon { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
