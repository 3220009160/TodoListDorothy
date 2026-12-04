using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace DesktopTodo
{
    public sealed class ColorSurface : Grid
    {
        protected override AutomationPeer OnCreateAutomationPeer() { return new SurfacePeer(this); }
        private sealed class SurfacePeer : FrameworkElementAutomationPeer
        {
            internal SurfacePeer(ColorSurface owner) : base(owner) { }
            protected override string GetClassNameCore() { return "ColorSurface"; }
            protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.Pane; }
            protected override bool IsControlElementCore() { return true; }
            protected override bool IsContentElementCore() { return true; }
        }
    }
}
