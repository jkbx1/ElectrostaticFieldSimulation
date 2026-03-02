namespace ElectrostaticField;

public enum ColorTheme { Gray, Red, Green, Blue, Full }
public enum LegendOrientation { Horizontal, Vertical }

public class ColorScale
{
    private Color[][] colors;

    public ColorScale()
    {
        colors = new Color[4][];
            for (int i = 0; i < 4; i++) colors[i] = new Color[256];

            for (int j = 0; j < 256; j++)
            {
                colors[(int)ColorTheme.Gray][j] = Color.FromArgb(255 - j, 255 - j, 255 - j);
                colors[(int)ColorTheme.Red][j] = Color.FromArgb(255, 255 - j, 255 - j);
                colors[(int)ColorTheme.Green][j] = Color.FromArgb(255 - j, 255, 255 - j);
                colors[(int)ColorTheme.Blue][j] = Color.FromArgb(255 - j, 255 - j, 255);
            }
        }

        private int Adjust(double color, double factor)
        {
            double gamma = 0.80;
            double max = 255;
            if (color <= 0.0) color = 0.01;

            double x = max * Math.Pow(color * factor, gamma);
            int xi = (int)Math.Floor(x);
            int xii = (int)Math.Ceiling(x);

            xi = Math.Clamp(xi, 0, 255);
            xii = Math.Clamp(xii, 0, 255);

            return (xii - x < x - xi) ? xii : xi;
        }

        private Color WavelengthToRGB(double wavelength)
        {
            double red = 0, green = 0, blue = 0, factor = 0;

            if (wavelength >= 380 && wavelength <= 439) { red = -(wavelength - 440) / (440 - 380); green = 0.0; blue = 1.0; }
            else if (wavelength >= 439 && wavelength <= 489) { red = 0.0; green = (wavelength - 440) / (490 - 440); blue = 1.0; }
            else if (wavelength >= 489 && wavelength <= 509) { red = 0.0; green = 1.0; blue = -(wavelength - 510) / (510 - 490); }
            else if (wavelength >= 509 && wavelength <= 579) { red = (wavelength - 510) / (580 - 510); green = 1.0; blue = 0.0; }
            else if (wavelength >= 579 && wavelength <= 644) { red = 1.0; green = -(wavelength - 645) / (645 - 580); blue = 0.0; }
            else if (wavelength >= 644 && wavelength <= 780) { red = 1.0; green = 0.0; blue = 0.0; }

            if (wavelength >= 380 && wavelength <= 419) factor = 0.3 + 0.7 * (wavelength - 380) / (420 - 380);
            else if (wavelength >= 419 && wavelength <= 700) factor = 1.0;
            else if (wavelength >= 700 && wavelength <= 780) factor = 0.3 + 0.7 * (780 - wavelength) / (780 - 700);

            return Color.FromArgb(Adjust(red, factor), Adjust(green, factor), Adjust(blue, factor));
        }

        public Color GetColor(ColorTheme theme, double pOverPMax)
        {
            if (theme != ColorTheme.Full)
            {
                int colorIndex = (int)(255.0 * pOverPMax);
                colorIndex = Math.Clamp(colorIndex, 0, 255);
                return colors[(int)theme][colorIndex];
            }
            
            double lambda = 380.0 + (780.0 - 380.0) * pOverPMax;
            return WavelengthToRGB(lambda);
        }

        public void DrawLegend(Graphics g, int xLG, int yLG, int width, int length, LegendOrientation orientation, ColorTheme theme, double min, double max, double absMax)
        {
            Rectangle rect = orientation == LegendOrientation.Horizontal ? new Rectangle(xLG, yLG, length, width) : new Rectangle(xLG, yLG, width, length);
            g.FillRectangle(Brushes.White, rect);
            g.DrawRectangle(Pens.White, rect);

            xLG += 2; yLG += 2;
            using Font font = new Font("Segoe UI", 11, FontStyle.Bold);
            using Brush bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0)); // Dark semi-transparent background

            string minStr = min.ToString("F2");
            string maxStr = max.ToString("F2");
            SizeF minSize = g.MeasureString(minStr, font);
            SizeF maxSize = g.MeasureString(maxStr, font);

            if (orientation == LegendOrientation.Horizontal)
            {
                width -= 4; length -= 5;
                for (int x = xLG; x <= xLG + length; x++)
                {
                    double p = (double)(x - xLG) / length * (max - min) / absMax;
                    using Pen pen = new Pen(GetColor(theme, p));
                    g.DrawLine(pen, x, yLG, x, yLG + width);
                }
                
                // Min label
                int yLbl = yLG - 22;
                g.FillRectangle(bgBrush, xLG, yLbl, minSize.Width, minSize.Height);
                g.DrawString(minStr, font, Brushes.White, xLG, yLbl);
                
                // Max label (right-aligned to the max boundary)
                float maxXLbl = xLG + length - maxSize.Width;
                g.FillRectangle(bgBrush, maxXLbl, yLbl, maxSize.Width, maxSize.Height);
                g.DrawString(maxStr, font, Brushes.White, maxXLbl, yLbl);
            }
            else
            {
                width -= 4; length -= 5;
                for (int y = yLG; y <= yLG + length; y++)
                {
                    double p = (1.0 - (double)(y - yLG) / length) * (max - min) / absMax;
                    using Pen pen = new Pen(GetColor(theme, p));
                    g.DrawLine(pen, xLG, y, xLG + width, y);
                }
                
                // Min label (bottom)
                float xLblMin = xLG - 10 - minSize.Width;
                float yLblMin = yLG + length - 15;
                g.FillRectangle(bgBrush, xLblMin, yLblMin, minSize.Width, minSize.Height);
                g.DrawString(minStr, font, Brushes.White, xLblMin, yLblMin);
                
                // Max label (top)
                float xLblMax = xLG - 10 - maxSize.Width;
                float yLblMax = yLG;
                g.FillRectangle(bgBrush, xLblMax, yLblMax, maxSize.Width, maxSize.Height);
                g.DrawString(maxStr, font, Brushes.White, xLblMax, yLblMax);
            }
        }
    }