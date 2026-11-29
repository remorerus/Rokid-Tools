using System.Drawing;
using System.Windows.Forms;
using RGRV101DC.WidgetSdk;

namespace Example.ClockWidget;

public sealed class ClockWidget : IHiRokidWidget
{
    public string Id => "example.clock";
    public string Name => "Clock";
    public string Version => "1.0.0";
    public string Description => "A simple native Windows widget sample.";

    public Control CreateView(HiRokidWidgetContext context)
    {
        var label = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(20, 30, 40),
            Text = DateTime.Now.ToString("HH:mm:ss")
        };
        var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (_, _) => label.Text = DateTime.Now.ToString("HH:mm:ss");
        timer.Start();
        label.Disposed += (_, _) => timer.Dispose();
        context.Log("Clock widget view created.");
        return label;
    }
}
