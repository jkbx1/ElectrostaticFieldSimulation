namespace ElectrostaticField;

public class ElectricCharge
{
    public double X { get; set; }
    public double Y { get; set; }
    public double R { get; set; }
    public double Q { get; set; }

    public void Draw(Graphics g)
    {
        Color color;
        string txt;
        if (Q < 0)
        {
            int val = Math.Clamp((int)(255 + Q), 0, 255);
            color = Color.FromArgb(val, val, 255);
            txt = "-";
        }
        else
        {
            int val = Math.Clamp((int)(255 - Q), 0, 255);
            color = Color.FromArgb(255, val, val);
            txt = "+";
        }

        using Brush brush = new SolidBrush(color);
        using Pen pen = new Pen(color);
        float rextX = (float)(X - R);
        float rectY = (float)(Y - R);
        float rectSize = (float)(2 * R);

        g.FillEllipse(brush, rextX, rectY, rectSize, rectSize);
        g.DrawEllipse(pen, rextX, rectY, rectSize, rectSize);

        using Font font = new Font("Arial", 12, FontStyle.Bold);
        SizeF textSize = g.MeasureString(txt, font);
        g.DrawString(txt, font, Brushes.WhiteSmoke, (float)X - textSize.Width / 2, (float)Y - textSize.Height / 2);
    }

    public bool Contains(PointF worldPoint)
    {
        double dx = worldPoint.X - X;
        double dy = worldPoint.Y - Y;
        return (dx * dx + dy * dy) <= (R * R);
    }
}