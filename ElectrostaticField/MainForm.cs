namespace ElectrostaticField;

public class MainForm : Form
{
    private PictureBox canvas = null!;
    private NumericUpDown numCharges = null!;
    private RadioButton rbRandomValues = null!, rbMaxValues = null!;
    private RadioButton rbRandomSigns = null!, rbPositiveSigns = null!, rbNegativeSigns = null!;
    private Button btnNewSystem = null!, btnDrawPotential = null!, btnExit = null!;
    private Panel gbValues = null!, gbSigns = null!;
    private ProgressBar progressBar = null!;

    private CheckBox cbShowVectors = null!, cbShowLines = null!;
    private CheckBox cbEnableParticles = null!, cbAddParticlesMode = null!;
    private Panel gbView = null!, gbParticles = null!;
    private Label lblZoom = null!;
    private System.Windows.Forms.Timer animationTimer = null!;
    private NumericUpDown numParticleMass = null!, numParticleCharge = null!;
    private NumericUpDown numMinCharge = null!, numMaxCharge = null!;

    private List<TestParticle> testParticles = new List<TestParticle>();

    // Slingshot state
    private bool isSlingshotting = false;
    private PointF slingshotWorldOrigin;
    private Point slingshotScreenStart, slingshotScreenCurrent;

    private float zoomFactor = 1.0f;
    private PointF panOffset = new PointF(0, 0);
    private bool isDraggingCanvas = false;
    private ElectricCharge? draggedCharge = null;
    private Point lastMousePos;

    private Bitmap? basePotentialBitmap = null;
    private List<(PointF from, PointF to)>? cachedVectorSegments = null;
    private List<(PointF from, PointF to)>? cachedLineSegments = null;
    private double[,]? calculatedVMatrix = null;
    private double cachedVMin, cachedVMax, cachedVRange;

    private List<ElectricCharge> charges = new List<ElectricCharge>();
    private ColorScale colorScale = new ColorScale();
    private Random random = new Random();
    private int previousChargeCount = 0;
    private bool potentialDrawn = false;

    public MainForm()
    {
        SetupUI();
        
        // Initialize cache states to the default checked buttons created in SetupUI
        previousValueRb = rbRandomValues;
        previousSignRb = rbRandomSigns;
        
        this.Shown += (s, e) => 
        {
            GenerateChargeSystem();
            DrawChargeSystem();
        };
    }

    private void SetupUI()
    {
        this.Text = "Electrostatic Field Simulator";
        this.WindowState = FormWindowState.Maximized;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.White;
        this.Font = new Font("Segoe UI", 10F, FontStyle.Regular);

        Panel controlPanel = new Panel { Dock = DockStyle.Right, Width = 280, BackColor = Color.FromArgb(37, 37, 38) };
        Panel bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 210, BackColor = Color.Transparent };
        Panel topPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
        
        controlPanel.Controls.Add(topPanel);
        controlPanel.Controls.Add(bottomPanel);
        topPanel.BringToFront();

        canvas = new PictureBox { Dock = DockStyle.Fill, BackColor = Color.Black };

        ToolTip tt = new ToolTip { AutoPopDelay = 10000, InitialDelay = 500, ReshowDelay = 100 };
        int yPos = 15;

        // ── Number of charges ────────────────────────────────────────────────
        Label lblCharges = new Label { Text = "Number of charges:", Top = yPos, Left = 15, AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
        yPos += 25;
        numCharges = new NumericUpDown { Top = yPos, Left = 15, Minimum = 1, Maximum = 150, Value = 5, Width = 250, BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        numCharges.ValueChanged += numCharges_ValueChanged;
        tt.SetToolTip(numCharges, "The exact number of point charges scattered on the canvas upon reset.");
        yPos += 35;

        Label div1 = new Label { Top = yPos, Left = 15, Width = 250, Height = 1, BackColor = Color.FromArgb(70, 70, 70) };
        yPos += 15;

        // ── Values section ───────────────────────────────────────────────────
        Label lblValuesTitle = new Label { Text = "Values", Top = yPos, Left = 15, AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
        yPos += 25;
        Label lblValuesDesc  = new Label { Text = "Set the magnitude of each charge.", Top = yPos, Left = 15, Width = 250, Height = 20, AutoSize = false, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8F, FontStyle.Italic) };
        yPos += 25;

        gbValues = new Panel { Top = yPos, Left = 15, Width = 250, Height = 175 };
        rbRandomValues = new RadioButton { Text = "Random", Top = 5, Left = 5, AutoSize = true, Checked = true };
        rbMaxValues    = new RadioButton { Text = "Maximum (1000)", Top = 35, Left = 5, AutoSize = true };
        tt.SetToolTip(rbRandomValues, "Vary magnitude for each individual charge between min and max.");
        tt.SetToolTip(rbMaxValues, "Uniformly apply 1000 to all charges.");

        Label lblRangeMin = new Label { Text = "Min:", Top = 70, Left = 5, AutoSize = true, ForeColor = Color.LightGray };
        numMinCharge = new NumericUpDown { Top = 68, Left = 55, Width = 185, Minimum = 1, Maximum = 1000, Value = 50, BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        tt.SetToolTip(numMinCharge, "Lowest allowable magnitude in random generation.");
            
        Label lblRangeMax = new Label { Text = "Max:", Top = 105, Left = 5, AutoSize = true, ForeColor = Color.LightGray };
        numMaxCharge = new NumericUpDown { Top = 103, Left = 55, Width = 185, Minimum = 1, Maximum = 1000, Value = 1000, BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        tt.SetToolTip(numMaxCharge, "Highest allowable magnitude in random generation.");
            
        Label lblRangeHint = new Label { Text = "Magnitude per charge", Top = 140, Left = 5, Width = 240, Height = 30, AutoSize = false, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8F) };

        numMinCharge.ValueChanged += (s, e) => { if (numMinCharge.Value > numMaxCharge.Value) numMaxCharge.Value = numMinCharge.Value; };
        numMaxCharge.ValueChanged += (s, e) => { if (numMaxCharge.Value < numMinCharge.Value) numMinCharge.Value = numMaxCharge.Value; };

        void UpdateRangeEnabled() { bool on = rbRandomValues.Checked;
            numMinCharge.Enabled = numMaxCharge.Enabled = on;
            lblRangeMin.ForeColor = lblRangeMax.ForeColor = lblRangeHint.ForeColor = on ? Color.LightGray : Color.DimGray; }
        rbRandomValues.Click += RadioButton_Click;
        rbMaxValues.Click    += RadioButton_Click;
        rbRandomValues.CheckedChanged += (s, e) => UpdateRangeEnabled();
        rbMaxValues.CheckedChanged    += (s, e) => UpdateRangeEnabled();

        gbValues.Controls.AddRange(new Control[] { rbRandomValues, rbMaxValues, lblRangeMin, numMinCharge, lblRangeMax, numMaxCharge, lblRangeHint });
        yPos += gbValues.Height + 10;

        Label div2 = new Label { Top = yPos, Left = 15, Width = 250, Height = 1, BackColor = Color.FromArgb(70, 70, 70) };
        yPos += 15;

        // ── Signs section ────────────────────────────────────────────────────
        Label lblSignsTitle = new Label { Text = "Signs", Top = yPos, Left = 15, AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
        yPos += 25;
        Label lblSignsDesc  = new Label { Text = "Polarity of generated charges.", Top = yPos, Left = 15, Width = 250, Height = 20, AutoSize = false, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8F, FontStyle.Italic) };
        yPos += 25;

        gbSigns = new Panel { Top = yPos, Left = 15, Width = 250, Height = 95 };
        rbRandomSigns   = new RadioButton { Text = "Random",   Top = 5,  Left = 5, AutoSize = true, Checked = true };
        rbPositiveSigns = new RadioButton { Text = "Positive", Top = 35, Left = 5, AutoSize = true };
        rbNegativeSigns = new RadioButton { Text = "Negative", Top = 65, Left = 5, AutoSize = true };
        tt.SetToolTip(rbRandomSigns, "Allow positive and negative charges mixed.");
        tt.SetToolTip(rbPositiveSigns, "Enforce all charges to act positively.");
        tt.SetToolTip(rbNegativeSigns, "Enforce all charges to act negatively.");
        rbRandomSigns.Click   += RadioButton_Click;
        rbPositiveSigns.Click += RadioButton_Click;
        rbNegativeSigns.Click += RadioButton_Click;
        gbSigns.Controls.AddRange(new Control[] { rbRandomSigns, rbPositiveSigns, rbNegativeSigns });
        yPos += gbSigns.Height + 10;
        
        Label div3 = new Label { Top = yPos, Left = 15, Width = 250, Height = 1, BackColor = Color.FromArgb(70, 70, 70) };
        yPos += 15;

        // ── View Options section ─────────────────────────────────────────────
        Label lblViewTitle = new Label { Text = "View Options", Top = yPos, Left = 15, AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
        yPos += 25;
        Label lblViewDesc  = new Label { Text = "Overlay field visualizations on the canvas.", Top = yPos, Left = 15, Width = 250, Height = 20, AutoSize = false, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8F, FontStyle.Italic) };
        yPos += 25;

        gbView = new Panel { Top = yPos, Left = 15, Width = 250, Height = 70 };
        cbShowVectors = new CheckBox { Text = "Show Vectors", Top = 5,  Left = 5, AutoSize = true, Checked = true };
        cbShowLines   = new CheckBox { Text = "Show Equipotential Lines", Top = 35, Left = 5, AutoSize = true, Checked = true };
        tt.SetToolTip(cbShowVectors, "Display force arrows indicating electric field direction.");
        tt.SetToolTip(cbShowLines, "Render contour lines mapping equal potentials.");
        cbShowVectors.CheckedChanged += (s, e) => { if (potentialDrawn) canvas.Invalidate(); };
        cbShowLines.CheckedChanged   += (s, e) => { if (potentialDrawn) canvas.Invalidate(); };
        gbView.Controls.AddRange(new Control[] { cbShowVectors, cbShowLines });
        yPos += gbView.Height + 10;
        
        Label div4 = new Label { Top = yPos, Left = 15, Width = 250, Height = 1, BackColor = Color.FromArgb(70, 70, 70) };
        yPos += 15;

        // ── Particle Simulation section ──────────────────────────────────────
        Label lblParticleTitle = new Label { Text = "Particle Simulation", Top = yPos, Left = 15, AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
        yPos += 25;
        Label lblParticleDesc  = new Label { Text = "Launch a test particle to observe field behavior.", Top = yPos, Left = 15, Width = 250, Height = 20, AutoSize = false, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8F, FontStyle.Italic) };
        yPos += 25;

        gbParticles = new Panel { Top = yPos, Left = 15, Width = 250, Height = 180 };
        cbEnableParticles  = new CheckBox { Text = "Enable Simulation", Top = 5,  Left = 5, AutoSize = true };
        cbAddParticlesMode = new CheckBox { Text = "Slingshot Mode",    Top = 35, Left = 5, AutoSize = true, Enabled = false };
        tt.SetToolTip(cbEnableParticles, "Activate physical motion simulation for generated test particles.");
        tt.SetToolTip(cbAddParticlesMode, "Add custom particles by clicking and dragging on the canvas.");
        cbEnableParticles.CheckedChanged += (s, e) => 
        { 
            if (cbEnableParticles.Checked) animationTimer.Start();
            else { animationTimer.Stop(); testParticles.Clear(); isSlingshotting = false; canvas.Invalidate(); }
            cbAddParticlesMode.Enabled = cbEnableParticles.Checked;
            if (!cbEnableParticles.Checked) cbAddParticlesMode.Checked = false;
        };

        Label lblParticleMass   = new Label { Text = "Mass:",   Top = 75, Left = 5, AutoSize = true, ForeColor = Color.LightGray };
        numParticleMass = new NumericUpDown { Top = 73, Left = 80, Width = 160, Minimum = 1, Maximum = 20, Value = 5, DecimalPlaces = 0, BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        tt.SetToolTip(numParticleMass, "Increase mass to slow particle acceleration (F=ma).");

        Label lblParticleCharge = new Label { Text = "Charge:", Top = 110, Left = 5, AutoSize = true, ForeColor = Color.LightGray };
        numParticleCharge = new NumericUpDown { Top = 108, Left = 80, Width = 160, Minimum = -1000, Maximum = 1000, Value = 100, DecimalPlaces = 0, BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        tt.SetToolTip(numParticleCharge, "Negative charges attract to positives. Positive to negatives.");

        Label lblSlingshotHint = new Label { Text = "Click+drag to aim && shoot", Top = 145, Left = 5, Width = 240, Height = 20, AutoSize = false, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8F) };

        gbParticles.Controls.AddRange(new Control[] { cbEnableParticles, cbAddParticlesMode, lblParticleMass, numParticleMass, lblParticleCharge, numParticleCharge, lblSlingshotHint });
        yPos += gbParticles.Height + 15;

        // ── Buttons ──────────────────────────────────────────────────────────
        btnNewSystem = new Button { Text = "New System", Top = yPos, Left = 15, Width = 250, Height = 40, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White, Cursor = Cursors.Hand };
        btnNewSystem.FlatAppearance.BorderSize = 0;
        btnNewSystem.Click += BtnNewSystem_Click;
        tt.SetToolTip(btnNewSystem, "Flush current simulation and populate canvas with random points.");
        yPos += 50;

        btnDrawPotential = new Button { Text = "Draw Potential Field", Top = yPos, Left = 15, Width = 250, Height = 40, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White, Cursor = Cursors.Hand };
        btnDrawPotential.FlatAppearance.BorderSize = 0;
        btnDrawPotential.Click += BtnDrawPotential_Click;
        tt.SetToolTip(btnDrawPotential, "Compute full grid space equations to color real-time fields.");
        yPos += 50;

        progressBar = new ProgressBar { Top = yPos, Left = 15, Width = 250, Height = 10, Visible = false, Style = ProgressBarStyle.Continuous };
        yPos += 20;

        Label bottomMargin = new Label { Top = yPos, Left = 15, Width = 10, Height = 10 };

        // ── Bottom Anchored: Zoom + Reset + Legend + Exit ────────────────────
        Button btnResetZoom = new Button
        {
            Text = "Reset", Left = 175, Width = 90, Height = 45, 
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(62, 62, 66),
            ForeColor = Color.White, Cursor = Cursors.Hand,
            Top = 20
        };
        btnResetZoom.FlatAppearance.BorderSize = 0;
        btnResetZoom.Click += (s, e) => ResetZoom();

        lblZoom = new Label
        {
            Text = "Zoom: 100%",
            Left = 15,
            Width = 160,
            AutoSize = false,
            ForeColor = Color.LightGray,
            Top = btnResetZoom.Top + (btnResetZoom.Height - 18) / 2
        };

        Label lblLegendDesc = new Label 
        { 
            Text = "Potential Legend:\nMin/Max are the relative bounds of\nthe electrical potential field.\n\nValues < 0: Negative Potential\nValues > 0: Positive Potential", 
            Left = 15, 
            Width = 250, 
            Height = 100,
            ForeColor = Color.DarkGray,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
            Top = 65
        };

        btnExit = new Button { Text = "Exit", Left = 15, Width = 250, Height = 35, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(62, 62, 66), ForeColor = Color.White, Cursor = Cursors.Hand };
        btnExit.Top = 160;
        btnExit.FlatAppearance.BorderSize = 0;
        btnExit.Click += (s, e) => Application.Exit();

        topPanel.Controls.AddRange(new Control[]
        {
            lblCharges, numCharges, div1,
            lblValuesTitle, lblValuesDesc, gbValues, div2,
            lblSignsTitle, lblSignsDesc, gbSigns, div3,
            lblViewTitle, lblViewDesc, gbView, div4,
            lblParticleTitle, lblParticleDesc, gbParticles,
            btnNewSystem, btnDrawPotential, progressBar, bottomMargin
        });

        bottomPanel.Controls.AddRange(new Control[]
        {
            lblZoom, btnResetZoom, lblLegendDesc, btnExit
        });
        
        canvas.Paint += Canvas_Paint;
        canvas.MouseEnter += (s, e) => canvas.Focus();
        canvas.MouseWheel += Canvas_MouseWheel;
        canvas.MouseDown += Canvas_MouseDown;
        canvas.MouseMove += Canvas_MouseMove;
        canvas.MouseUp += Canvas_MouseUp;

        this.Controls.Add(canvas);
        this.Controls.Add(controlPanel);

        animationTimer = new System.Windows.Forms.Timer { Interval = 20 };
        animationTimer.Tick += AnimationTimer_Tick;
    }

    private void AnimationTimer_Tick(object? sender, EventArgs e)
    {
        if (testParticles.Count == 0) return;

        double dt = 0.5;
        for (int i = testParticles.Count - 1; i >= 0; i--)
        {
            var p = testParticles[i];
            double ex = 0, ey = 0;
            bool hitCharge = false;

            foreach (var c in charges)
            {
                double dx = p.X - c.X;
                double dy = p.Y - c.Y;
                double r2 = dx * dx + dy * dy;
                double r = Math.Sqrt(r2);
                if (r < c.R) { hitCharge = true; break; }
                
                // E field component: E = Q / r^2 * unit_vec
                double mag = c.Q / (r2 * r);
                ex += mag * dx;
                ey += mag * dy;
            }

            if (hitCharge)
            {
                testParticles.RemoveAt(i);
                continue;
            }

            // F = q * E,  a = F / m
            double ax = p.ParticleCharge * ex / p.Mass;
            double ay = p.ParticleCharge * ey / p.Mass;

            p.VX += (float)(ax * dt);
            p.VY += (float)(ay * dt);

            // Record position before moving (for trail)
            p.Trail.Enqueue(new PointF(p.X, p.Y));
            if (p.Trail.Count > TestParticle.MaxTrailLength)
                p.Trail.Dequeue();

            p.X += p.VX * (float)dt;
            p.Y += p.VY * (float)dt;

            // Remove if out of bounds (with some margin)
            if (p.X < -2000 || p.X > 5000 || p.Y < -2000 || p.Y > 5000)
                testParticles.RemoveAt(i);
        }
        canvas.Invalidate();
    }

    private void ResetZoom()
    {
        zoomFactor = 1.0f;
        panOffset = new PointF(0, 0);
        if (lblZoom != null) lblZoom.Text = "Zoom: 100%";
        canvas.Invalidate();
    }

    private void SetControlsEnabled(bool enabled)
    {
        numCharges.Enabled = enabled;
        gbValues.Enabled = enabled;
        gbSigns.Enabled = enabled;
        gbView.Enabled = enabled;
        btnNewSystem.Enabled = enabled;
        btnDrawPotential.Enabled = enabled;
    }

    private bool CheckPotentialWarning()
    {
        if (potentialDrawn)
        {
            var result = MessageBox.Show("Changing the system configuration will discard the drawn potential. Do you want to continue?", "Confirm Change", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.No) return false;
        }
        return true;
    }

    private void BtnNewSystem_Click(object? sender, EventArgs e)
    {
        if (!CheckPotentialWarning()) return;

        basePotentialBitmap = null;
        potentialDrawn = false;
        previousChargeCount = 0;
        ResetZoom();
        GenerateChargeSystem();
        DrawChargeSystem();
    }

    private void numCharges_ValueChanged(object? sender, EventArgs e)
    {
        if (!CheckPotentialWarning())
        {
            numCharges.ValueChanged -= numCharges_ValueChanged;
            int safeValue = Math.Max((int)numCharges.Minimum, Math.Min((int)numCharges.Maximum, charges.Count));
            if (safeValue == 0) safeValue = (int)numCharges.Minimum; // Absolute fallback in case count was 0
            numCharges.Value = safeValue;
            numCharges.ValueChanged += numCharges_ValueChanged;
            return;
        }
        
        basePotentialBitmap = null; // Prevent stale field display during math
        potentialDrawn = false;
        previousChargeCount = charges.Count;
        ResetZoom();
        GenerateChargeSystem();
        DrawChargeSystem();
    }

    private RadioButton? previousValueRb = null;
    private RadioButton? previousSignRb = null;

    private void RadioButton_Click(object? sender, EventArgs e)
    {
        if (!(sender is RadioButton rb)) return;

        bool isValuesGroup = gbValues.Controls.Contains(rb);
        RadioButton? previousRb = isValuesGroup ? previousValueRb : previousSignRb;

        if (!CheckPotentialWarning())
        {
            if (previousRb != null && previousRb != rb)
            {
                // Unhook events temporarily so we don't trigger an infinite loop when reverting state
                rbRandomValues.Click -= RadioButton_Click;
                rbMaxValues.Click -= RadioButton_Click;
                rbRandomSigns.Click -= RadioButton_Click;
                rbPositiveSigns.Click -= RadioButton_Click;
                rbNegativeSigns.Click -= RadioButton_Click;
                
                previousRb.Checked = true;

                rbRandomValues.Click += RadioButton_Click;
                rbMaxValues.Click += RadioButton_Click;
                rbRandomSigns.Click += RadioButton_Click;
                rbPositiveSigns.Click += RadioButton_Click;
                rbNegativeSigns.Click += RadioButton_Click;
            }
            return;
        }

        // Save new state
        if (isValuesGroup) previousValueRb = rb;
        else previousSignRb = rb;

        basePotentialBitmap = null; // Clear stale field
        potentialDrawn = false;
        previousChargeCount = 0;
        ResetZoom();
        GenerateChargeSystem();
        DrawChargeSystem();
    }

    private void GenerateChargeSystem()
    {
        if (numCharges == null || rbRandomValues == null || rbRandomSigns == null || rbNegativeSigns == null) return;
        
        testParticles.Clear(); // Clear particles on new system
        cachedVectorSegments = null;
        cachedLineSegments = null;

        int currentCount = (int)numCharges.Value;
        if (currentCount < charges.Count)
        {
            charges = charges.GetRange(0, currentCount);
            return;
        }

        int width = canvas.Width > 800 ? canvas.Width : 800;
        int height = canvas.Height > 600 ? canvas.Height : 600;
        double R = 12;

        for (int i = previousChargeCount; i < currentCount; i++)
        {
            int maxX = Math.Max(1, width - (int)(2 * R) - 100);
            int maxY = Math.Max(1, height - (int)(2 * R) - 100);
            
            double x = 0, y = 0;
            bool overlap = true;
            int attempts = 0;
            
            while (overlap && attempts < 100)
            {
                overlap = false;
                x = R + random.Next(maxX);
                y = R + random.Next(maxY);
                
                for (int j = 0; j < i; j++)
                {
                    double r = Math.Sqrt(Math.Pow(x - charges[j].X, 2) + Math.Pow(y - charges[j].Y, 2));
                    if (r < 2 * R) { overlap = true; break; }
                }
                attempts++;
            }

            if (overlap) break; // If too crowded, stop adding.

            double Q = 1000;
            if (rbRandomValues.Checked)
            {
                int minQ = (int)numMinCharge.Value;
                int maxQ = (int)numMaxCharge.Value;
                int mag = minQ + (maxQ > minQ ? random.Next(maxQ - minQ + 1) : 0);

                if (rbRandomSigns.Checked)
                    Q = random.Next(2) == 0 ? mag : -mag;
                else
                {
                    Q = mag;
                    if (rbNegativeSigns.Checked) Q = -Q;
                }
            }
            else // Maximum
            {
                if (rbNegativeSigns.Checked) Q = -Q;
                if (rbRandomSigns.Checked && random.Next(2) == 0) Q = -Q;
            }

            if (i < charges.Count) charges[i] = new ElectricCharge { X = x, Y = y, R = R, Q = Q };
            else charges.Add(new ElectricCharge { X = x, Y = y, R = R, Q = Q });
        }
    }

    private void DrawChargeSystem()
    {
        canvas.Image = null; // Rely on Canvas_Paint for all rendering
        canvas.Invalidate();
    }

    private void BtnDrawPotential_Click(object? sender, EventArgs e)
    {
        if (potentialDrawn)
        {
            MessageBox.Show("Potential is already drawn. Please generate a new system.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int width = canvas.Width, height = canvas.Height;
        basePotentialBitmap = null; // Clear old field before new calculation
        SetControlsEnabled(false);
        progressBar.Visible = true;
        progressBar.Maximum = width; // Only track math computations
        progressBar.Value = 0;

        Bitmap? existingBmp = canvas.Image as Bitmap;
        Bitmap bmp = (existingBmp != null && existingBmp.Width == width && existingBmp.Height == height) 
                     ? existingBmp 
                     : new Bitmap(width, height);

        double vMin = 1000, vMax = -1000;
        double[,] vMatrix = new double[width, height];
        object minMaxLock = new object();
        
        // Progress bar is hard to safely synchronize efficiently in Parallel.For without bottlenecks.
        // We will just show an indeterminate progress bar while calculating.
        progressBar.Style = ProgressBarStyle.Marquee;

        // Calculate VMatrix in Parallel
        Parallel.For(0, width, x =>
        {
            double localMin = 1000;
            double localMax = -1000;

            for (int y = 0; y < height; y++)
            {
                double V = 0;
                bool inside = false;
                foreach (var c in charges)
                {
                    double dx = x - c.X;
                    double dy = y - c.Y;
                    double r2 = dx * dx + dy * dy;
                    if (r2 <= c.R * c.R) { inside = true; break; }
                    V += -c.Q / Math.Sqrt(r2);
                }
                
                if (inside) continue;

                vMatrix[x, y] = V;
                if (V < localMin) localMin = V;
                if (V > localMax) localMax = V;
            }

            lock (minMaxLock)
            {
                if (localMin < vMin) vMin = localMin;
                if (localMax > vMax) vMax = localMax;
            }
        });

        // Math computation finished
        Application.DoEvents(); 

        double vRange = vMax - vMin;

        // Draw Pixels using LockBits and unsafe pointers with a sweeping animation
        System.Drawing.Imaging.BitmapData bmpData = bmp.LockBits(
            new Rectangle(0, 0, width, height),
            System.Drawing.Imaging.ImageLockMode.ReadWrite,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);

        // Pre-calculate theme colors to avoid virtual calls inside the inner loop
        Color[] themeColors = new Color[256];
        for (int i = 0; i < 256; i++)
        {
            themeColors[i] = colorScale.GetColor(ColorTheme.Full, i / 255.0);
        }

        unsafe
        {
            byte* ptrFirstPixel = (byte*)bmpData.Scan0;
            int stride = bmpData.Stride;

            // We do the sweeping animation over the X axis, right to left.
            // Since LockBits is active, we can't draw the Bitmap to screen until we unlock it.
            // To animate, we unlock, draw, and lock again every few columns.
            int stepSize = 15; // Width of sweep columns

            for (int xChunk = width - 1; xChunk >= 0; xChunk -= stepSize)
            {
                int endX = xChunk;
                int startX = Math.Max(0, xChunk - stepSize + 1);

                Parallel.For(0, height, y =>
                {
                    byte* currentLine = ptrFirstPixel + (y * stride);
                    for (int x = startX; x <= endX; x++)
                    {
                        if (vMatrix[x, y] == 0 && Math.Abs(vMatrix[x, y]) < 1e-9)
                        {
                            currentLine[x * 4 + 0] = 0;
                            currentLine[x * 4 + 1] = 0;
                            currentLine[x * 4 + 2] = 0;
                            currentLine[x * 4 + 3] = 0;
                            continue;
                        }

                        double vp = (vMatrix[x, y] - vMin) / vRange;
                        int colorIdx = (int)(vp * 255.0);
                        colorIdx = Math.Clamp(colorIdx, 0, 255);
                        Color c = themeColors[colorIdx];
                        
                        int idx = x * 4;
                        currentLine[idx + 0] = c.B;
                        currentLine[idx + 1] = c.G;
                        currentLine[idx + 2] = c.R;
                        currentLine[idx + 3] = 255;
                    }
                });

                // Briefly unlock to render the progress to the canvas, then re-lock
                bmp.UnlockBits(bmpData);
                
                // Update the field to be drawn in Canvas_Paint with transforms
                basePotentialBitmap = bmp;

                // Trigger Canvas_Paint to draw the updated bitmap with charges and transforms
                canvas.Invalidate();
                canvas.Refresh(); // Force immediate redraw

                if (startX > 0)
                {
                    bmpData = bmp.LockBits(
                        new Rectangle(0, 0, width, height),
                        System.Drawing.Imaging.ImageLockMode.ReadWrite,
                        System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    ptrFirstPixel = (byte*)bmpData.Scan0;
                }
            }
        }
        
        basePotentialBitmap = bmp;
        calculatedVMatrix = vMatrix;
        cachedVMin = vMin;
        cachedVMax = vMax;
        cachedVRange = vRange;

        cachedVectorSegments = null;
        cachedLineSegments = null;

        canvas.Image = null; // We always draw in Paint event now
        SetControlsEnabled(true);
        Thread.Sleep(200); 
        progressBar.Visible = false;
        potentialDrawn = true;
        
        canvas.Invalidate();
    }

    private void Canvas_MouseWheel(object? sender, MouseEventArgs e)
    {
        if (!potentialDrawn) return;
        
        float oldZoom = zoomFactor;
        if (e.Delta > 0) zoomFactor *= 1.25f;
        else zoomFactor /= 1.25f;
        
        zoomFactor = Math.Clamp(zoomFactor, 0.5f, 20.0f);
        
        float cursorX = (e.X - panOffset.X) / oldZoom;
        float cursorY = (e.Y - panOffset.Y) / oldZoom;

        panOffset.X = e.X - cursorX * zoomFactor;
        panOffset.Y = e.Y - cursorY * zoomFactor;

        lblZoom.Text = $"Zoom: {(int)(zoomFactor * 100)}%";
        canvas.Invalidate();
    }

    private PointF ToWorld(Point screenPoint)
    {
        return new PointF(
            (screenPoint.X - panOffset.X) / zoomFactor,
            (screenPoint.Y - panOffset.Y) / zoomFactor
        );
    }

    private void Canvas_MouseDown(object? sender, MouseEventArgs e)
    {
        canvas.Focus(); 
        if (e.Button == MouseButtons.Left)
        {
            PointF worldPoint = ToWorld(e.Location);

            if (cbAddParticlesMode.Checked)
            {
                // Begin slingshot aim
                isSlingshotting = true;
                slingshotWorldOrigin = worldPoint;
                slingshotScreenStart = e.Location;
                slingshotScreenCurrent = e.Location;
                return;
            }
            
            // Priority: Drag charge if clicked on one
            foreach (var charge in charges)
            {
                if (charge.Contains(worldPoint))
                {
                    draggedCharge = charge;
                    lastMousePos = e.Location;
                    return;
                }
            }

            // Fallback: Pan canvas if clicked on empty space
            isDraggingCanvas = true;
            lastMousePos = e.Location;
        }
    }

    private void Canvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (isSlingshotting)
        {
            slingshotScreenCurrent = e.Location;
            canvas.Invalidate(); // redraw slingshot arrow preview
        }
        else if (draggedCharge != null)
        {
            PointF worldDelta = new PointF(
                (e.X - lastMousePos.X) / zoomFactor,
                (e.Y - lastMousePos.Y) / zoomFactor
            );
            draggedCharge.X += worldDelta.X;
            draggedCharge.Y += worldDelta.Y;
            lastMousePos = e.Location;
            canvas.Invalidate();
        }
        else if (isDraggingCanvas)
        {
            panOffset.X += e.X - lastMousePos.X;
            panOffset.Y += e.Y - lastMousePos.Y;
            lastMousePos = e.Location;
            canvas.Invalidate();
        }
    }

    private void Canvas_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (isSlingshotting)
            {
                isSlingshotting = false;
                // velocity = drag vector reversed, scaled by a factor / zoomFactor
                float velScale = 0.3f / zoomFactor;
                float vx = -(slingshotScreenCurrent.X - slingshotScreenStart.X) * velScale;
                float vy = -(slingshotScreenCurrent.Y - slingshotScreenStart.Y) * velScale;
                double mass   = (double)numParticleMass.Value;
                double charge = (double)numParticleCharge.Value;
                testParticles.Add(new TestParticle
                {
                    X = slingshotWorldOrigin.X,
                    Y = slingshotWorldOrigin.Y,
                    VX = vx,
                    VY = vy,
                    Mass = mass,
                    ParticleCharge = charge
                });
                canvas.Invalidate();
                return;
            }

            if (draggedCharge != null)
            {
                bool wasDrawn = potentialDrawn;
                potentialDrawn = false; // Mark field as dirty
                
                if (wasDrawn)
                    BtnDrawPotential_Click(null, EventArgs.Empty);
                
                draggedCharge = null;
                canvas.Invalidate();
            }
            isDraggingCanvas = false;
        }
    }

    private void Canvas_Paint(object? sender, PaintEventArgs e)
    {
        // Apply world transformation first
        e.Graphics.TranslateTransform(panOffset.X, panOffset.Y);
        e.Graphics.ScaleTransform(zoomFactor, zoomFactor);

        if (basePotentialBitmap != null)
        {
            // Draw the base potential heatmap — even during sweep, respect zoom/pan
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            e.Graphics.DrawImageUnscaled(basePotentialBitmap, 0, 0);
            
            if (potentialDrawn)
            {
                // Switch to antialiased mode for sharp vector geometry; reset PixelOffsetMode so ellipses aren't blocky
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Default;
                
                if (cbShowLines.Checked && calculatedVMatrix != null)
                {
                    if (cachedLineSegments == null)
                        cachedLineSegments = BuildEquipotentialSegments(basePotentialBitmap.Width, basePotentialBitmap.Height, calculatedVMatrix);

                    // Use constant screen-pixel width so lines don't thicken too much when zoomed
                    using Pen pen = new Pen(Color.FromArgb(80, 0, 0, 0), 1f / zoomFactor);
                    foreach (var (from, to) in cachedLineSegments)
                        e.Graphics.DrawLine(pen, from, to);
                }
                
                if (cbShowVectors.Checked)
                {
                    if (cachedVectorSegments == null)
                        cachedVectorSegments = BuildVectorSegments(basePotentialBitmap.Width, basePotentialBitmap.Height);

                    // Keep pen in world-space units (scales naturally with zoom)
                    using Pen pen = new Pen(Color.FromArgb(140, 255, 255, 255), 1.5f);
                    pen.CustomEndCap = new System.Drawing.Drawing2D.AdjustableArrowCap(4, 4);
                    foreach (var (from, to) in cachedVectorSegments)
                        e.Graphics.DrawLine(pen, from, to);
                }
            }
        }
        
        // Always draw charges and particles in world space
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Default;

        foreach (var charge in charges) charge.Draw(e.Graphics);

        // Draw particle trails and bodies in world space
        foreach (var p in testParticles)
        {
            var trailPoints = p.Trail.ToArray();
            int trailCount = trailPoints.Length;
            for (int ti = 1; ti < trailCount; ti++)
            {
                float t = (float)ti / trailCount;
                int alpha = (int)(60 + t * 195);
                float width = Math.Max(1.0f, t * 6.0f / zoomFactor);
                using Pen trailPen = new Pen(Color.FromArgb(alpha, 0, 220, 255), width);
                e.Graphics.DrawLine(trailPen, trailPoints[ti - 1], trailPoints[ti]);
            }

            float visualSize = Math.Max(10.0f, 20.0f / zoomFactor);
            float offset = visualSize / 2f;

            using Brush pBrush = new SolidBrush(Color.Black);
            e.Graphics.FillEllipse(pBrush, p.X - offset, p.Y - offset, visualSize, visualSize);

            using Pen pPen = new Pen(Color.White, 3.0f / zoomFactor);
            e.Graphics.DrawEllipse(pPen, p.X - offset, p.Y - offset, visualSize, visualSize);
        }

        e.Graphics.ResetTransform();

        // Slingshot preview arrow — drawn in screen space (after ResetTransform)
        if (isSlingshotting)
        {
            // Convert world origin (spawn point) to screen
            float sx = slingshotWorldOrigin.X * zoomFactor + panOffset.X;
            float sy = slingshotWorldOrigin.Y * zoomFactor + panOffset.Y;
            PointF screenOrigin = new PointF(sx, sy);
            PointF mousePt = new PointF(slingshotScreenCurrent.X, slingshotScreenCurrent.Y);

            // Arrow: tail at mouse, head at spawn point — shows the "rubber band" pull
            using Pen arrowPen = new Pen(Color.FromArgb(230, 255, 165, 0), 2.5f);
            arrowPen.CustomEndCap = new System.Drawing.Drawing2D.AdjustableArrowCap(6, 6);
            e.Graphics.DrawLine(arrowPen, mousePt, screenOrigin);
        }
        
        if (potentialDrawn)
        {
            colorScale.DrawLegend(e.Graphics, 30, canvas.Height - 65, 40, Math.Max(200, canvas.Width - 80), LegendOrientation.Horizontal, ColorTheme.Full, cachedVMin, cachedVMax, cachedVRange);
        }
    }

    private List<(PointF from, PointF to)> BuildVectorSegments(int width, int height)
    {
        var segments = new List<(PointF, PointF)>();
        int step = 20;
        int arrowLength = 15;

        for (int x = step; x < width; x += step)
        {
            for (int y = step; y < height; y += step)
            {
                double ex = 0, ey = 0;
                bool insideCharge = false;

                foreach (var c in charges)
                {
                    double dx = x - c.X;
                    double dy = y - c.Y;
                    double r2 = dx * dx + dy * dy;
                    double r = Math.Sqrt(r2);
                    if (r <= c.R) { insideCharge = true; break; }
                    double eMag = c.Q / r2;
                    ex += eMag * (dx / r);
                    ey += eMag * (dy / r);
                }

                if (insideCharge) continue;

                double eTot = Math.Sqrt(ex * ex + ey * ey);
                if (eTot > 1e-6)
                {
                    ex /= eTot; ey /= eTot;
                    segments.Add((new PointF(x, y), new PointF(x + (float)(ex * arrowLength), y + (float)(ey * arrowLength))));
                }
            }
        }
        return segments;
    }

    private List<(PointF from, PointF to)> BuildEquipotentialSegments(int width, int height, double[,] vMatrix)
    {
        var segments = new List<(PointF, PointF)>();
        double vMin = 1000, vMax = -1000;
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (vMatrix[x, y] == 0 && Math.Abs(vMatrix[x, y]) < 1e-9) continue;
                if (vMatrix[x, y] < vMin) vMin = vMatrix[x, y];
                if (vMatrix[x, y] > vMax) vMax = vMatrix[x, y];
            }

        int numLines = 30;
        double stepInterval = (vMax - vMin) / numLines;
        if (stepInterval == 0) return segments;

        int step = 2;
        for (int x = 0; x < width - step; x += step)
        {
            for (int y = 0; y < height - step; y += step)
            {
                double v1 = vMatrix[x, y], v2 = vMatrix[x + step, y];
                double v3 = vMatrix[x + step, y + step], v4 = vMatrix[x, y + step];
                if (v1 == 0 || v2 == 0 || v3 == 0 || v4 == 0) continue;

                double cellMin = Math.Min(Math.Min(v1, v2), Math.Min(v3, v4));
                double cellMax = Math.Max(Math.Max(v1, v2), Math.Max(v3, v4));
                int minLevel = (int)Math.Floor((cellMin - vMin) / stepInterval);
                int maxLevel = (int)Math.Floor((cellMax - vMin) / stepInterval);

                if (minLevel == maxLevel) continue;

                for (int l = minLevel + 1; l <= maxLevel; l++)
                {
                    double threshold = vMin + l * stepInterval;
                    int cellType = 0;
                    if (v1 > threshold) cellType |= 1;
                    if (v2 > threshold) cellType |= 2;
                    if (v3 > threshold) cellType |= 4;
                    if (v4 > threshold) cellType |= 8;
                    if (cellType == 0 || cellType == 15) continue;

                    PointF top    = new PointF(Lerp(x, x + step, v1, v2, threshold), y);
                    PointF right  = new PointF(x + step, Lerp(y, y + step, v2, v3, threshold));
                    PointF bottom = new PointF(Lerp(x, x + step, v4, v3, threshold), y + step);
                    PointF left   = new PointF(x, Lerp(y, y + step, v1, v4, threshold));

                    switch (cellType)
                    {
                        case 1:  case 14: segments.Add((left,   top));    break;
                        case 2:  case 13: segments.Add((top,    right));   break;
                        case 3:  case 12: segments.Add((left,   right));   break;
                        case 4:  case 11: segments.Add((right,  bottom));  break;
                        case 6:  case 9:  segments.Add((top,    bottom));  break;
                        case 7:  case 8:  segments.Add((left,   bottom));  break;
                        case 5:  segments.Add((left, top));    segments.Add((right, bottom)); break;
                        case 10: segments.Add((top,  right));  segments.Add((left,  bottom)); break;
                    }
                }
            }
        }
        return segments;
    }

    private float Lerp(float a, float b, double vA, double vB, double t)
    {
        if (Math.Abs(vA - vB) < 1e-9) return a;
        return a + (b - a) * (float)((t - vA) / (vB - vA));
    }

    // Overriding WndProc to completely intercept movement commands
    // 0x0112 is WM_SYSCOMMAND, 0xF012 is SC_DRAGMOVE, 0xF120 is SC_RESTORE (clicking the title bar occasionally triggers this too)
    // 0x00A3 is WM_NCLBUTTONDBLCLK (double clicking the title bar)
    protected override void WndProc(ref Message m)
    {
        const int WM_SYSCOMMAND = 0x0112;
        const int SC_RESTORE = 0xF120;
        const int SC_RESTORE2 = 0xF122; // Maximized window restore action
        const int SC_DRAGMOVE = 0xF012;
        const int SC_DRAGMOVE2 = 0xF010;
        const int WM_NCLBUTTONDBLCLK = 0x00A3;
        
        // Block double clicking the title bar to restore down
        if (m.Msg == WM_NCLBUTTONDBLCLK)
        {
            m.Result = IntPtr.Zero;
            return;
        }

        // Block dragging the title bar or restoring down
        if (m.Msg == WM_SYSCOMMAND)
        {
            int command = m.WParam.ToInt32() & 0xfff0;
            if (command == SC_RESTORE || 
                command == SC_RESTORE2 || 
                command == SC_DRAGMOVE || 
                command == SC_DRAGMOVE2)
            {
                m.Result = IntPtr.Zero;
                return;
            }
        }

        base.WndProc(ref m);
    }
}

public class TestParticle
{
    public const int MaxTrailLength = 80;

    public float X { get; set; }
    public float Y { get; set; }
    public float VX { get; set; }
    public float VY { get; set; }
    public double Mass { get; set; } = 1.0;
    public double ParticleCharge { get; set; } = 1.0;
    public Queue<PointF> Trail { get; } = new Queue<PointF>();
}