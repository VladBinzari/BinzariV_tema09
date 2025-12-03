using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using OpenTK;
using OpenTK.Graphics.OpenGL;

namespace OpenTK_winforms_z02 {
    public partial class Form1 : Form {

        //Stări de control cameră.
        private int eyePosX, eyePosY, eyePosZ;

        private Point mousePos;
        private float camDepth;

        //Stări de control mouse.
        private bool statusControlMouse2D, statusControlMouse3D, statusMouseDown;

        //Stări de control axe de coordonate.
        private bool statusControlAxe;

        //Stări de control iluminare.
        private bool lightON;
        private bool lightON_0;


        //Dim valuesAmbientTemplate0() As Single = {255, 0, 0, 1.0}      //Valori alternative ambientale(lumină colorată)
        //# SET 1
        private float[] valuesAmbientTemplate0 = new float[] { 0.1f, 0.1f, 0.1f, 1.0f };
        private float[] valuesDiffuseTemplate0 = new float[] { 1.0f, 1.0f, 1.0f, 1.0f };
        private float[] valuesSpecularTemplate0 = new float[] { 0.1f, 0.1f, 0.1f, 1.0f };
        private float[] valuesPositionTemplate0 = new float[] { 0.0f, 0.0f, 5.0f, 1.0f };
        //# SET 2
        //private float[] valuesAmbientTemplate0 = new float[] { 0.2f, 0.2f, 0.2f, 1.0f };
        //private float[] valuesDiffuseTemplate0 = new float[] { 1.0f, 1.0f, 1.0f, 1.0f };
        //private float[] valuesSpecularTemplate0 = new float[] { 1.0f, 1.0f, 1.0f, 1.0f };
        //private float[] valuesPositionTemplate0 = new float[] { 1.0f, 1.0f, 1.0f, 0.0f };

        private float[] valuesAmbient0 = new float[4];
        private float[] valuesDiffuse0 = new float[4];
        private float[] valuesSpecular0 = new float[4];
        private float[] valuesPosition0 = new float[4];

        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   SLOT MACHINE
        private int[] slotTextures = new int[10];  // Texturi pentru simboluri: 7, cireșe, 10x, JACKPOT, etc.
        private int reelFrameTexture = 0;  // Textura pentru cadrul reel-ului (fundal albastru + bordură roșie)
        private int[] currentSlotSymbols = new int[3];  // Simbolurile curente pentru cele 3 sloturi
        private int[] finalSlotSymbols = new int[3];  // Simbolurile finale (după rotire)
        private bool isSpinning = false;
        private int cyclesRemaining = 0;
        private int totalCycles = 5;
        private Timer slotTimer;
        private Random random = new Random();
        private bool slotTexturesLoaded = false;

        // Reel-uri cu simboluri (ca în codul C++)
        private char[] LReel = { 'A', 'C', 'A', 'A', 'C', 'G', 'G', 'G', 'F', 'C', 'F', 'F', 'D', 'E', 'E', 'E', 'D', 'D', 'D', 'K', 'K', 'K' };
        private char[] CReel = { 'K', 'K', 'E', 'K', 'E', 'F', 'F', 'F', 'G', 'E', 'G', 'G', 'D', 'C', 'C', 'C', 'D', 'D', 'D', 'A', 'A', 'A' };
        private char[] RReel = { 'D', 'D', 'F', 'D', 'F', 'F', 'E', 'E', 'G', 'E', 'G', 'G', 'D', 'K', 'K', 'K', 'A', 'A', 'A', 'C', 'C', 'C' };

        // Sistem de credite și pariuri
        private int credits = 0;
        private int currentBet = 50;  // Pariul curent (50, 100, 150, 200)
        private int[] betAmounts = { 50, 100, 150, 200 };

        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   ON_LOAD
        public Form1() {
            InitializeComponent();

            /// TODO:
            /// În fișierul <Form1.Designer.cs>, la linia 26 înlocuiți conțînutul original cu linia de mai jos:
            ///         this.GlControl1 = new OpenTK.GLControl(new OpenTK.Graphics.GraphicsMode(32, 24, 0, 8));
            /// Acest mod de inițializare va activa antialiasing-ul (multisampling MSAA la 8x).
            /// ATENTȚIE!
            /// Veți pierde designerul grafic. Aplicația funcționează dar pentru a putea accesa designerul grafic va trebui să reveniți la constructorul
            /// implicit al controlului OpenTK!
        }

        private void Form1_Load(object sender, EventArgs e) {

            SetupValues();
            SetupWindowGUI();
            InitializeSlotMachine();
        }

        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   SETARI INIȚIALE
        private void SetupValues() {
            // Setări cameră optimizate pentru slot machine
            eyePosX = 0;
            eyePosY = 0;
            eyePosZ = 30;

            camDepth = 1.0f;

            setLight0Values();

            numericXeye.Value = eyePosX;
            numericYeye.Value = eyePosY;
            numericZeye.Value = eyePosZ;

            // Inițializare slot machine
            currentSlotSymbols[0] = 0;
            currentSlotSymbols[1] = 0;
            currentSlotSymbols[2] = 0;
            finalSlotSymbols[0] = 0;
            finalSlotSymbols[1] = 0;
            finalSlotSymbols[2] = 0;
            isSpinning = false;
            cyclesRemaining = 0;
            credits = 1000;  // Credite inițiale
            currentBet = 50;
        }

        private void SetupWindowGUI() {

            setControlMouse2D(false);
            setControlMouse3D(false);

            numericCameraDepth.Value = (int)camDepth;

            setControlAxe(true);

            setIlluminationStatus(false);
            setSource0Status(false);

            setTrackLigh0Default();
            setColorAmbientLigh0Default();
            setColorDifuseLigh0Default();
            setColorSpecularLigh0Default();
        }



        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   CONTROL CAMERĂ

        //Controlul camerei după axa X cu spinner numeric (un cadran).
        private void numericXeye_ValueChanged(object sender, EventArgs e) {
            eyePosX = (int)numericXeye.Value;
            GlControl1.Invalidate(); //Forțează redesenarea întregului control OpenGL. Modificările vor fi luate în considerare (actualizare).
        }
        //Controlul camerei după axa Y cu spinner numeric (un cadran).
        private void numericYeye_ValueChanged(object sender, EventArgs e) {
            eyePosY = (int)numericYeye.Value;
            GlControl1.Invalidate(); //Forțează redesenarea întregului control OpenGL. Modificările vor fi luate în considerare (actualizare).
        }
        //Controlul camerei după axa Z cu spinner numeric (un cadran).
        private void numericZeye_ValueChanged(object sender, EventArgs e) {
            eyePosZ = (int)numericZeye.Value;
            GlControl1.Invalidate(); //Forțează redesenarea întregului control OpenGL. Modificările vor fi luate în considerare (actualizare).
        }
        //Controlul adâncimii camerei față de (0,0,0).
        private void numericCameraDepth_ValueChanged(object sender, EventArgs e) {
            camDepth = 1 + ((float)numericCameraDepth.Value) * 0.1f;
            GlControl1.Invalidate();
        }


        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   CONTROL MOUSE
        //Setăm variabila de stare pentru rotația în 2D a mouseului.
        private void setControlMouse2D(bool status) {
            if (status == false) {
                statusControlMouse2D = false;
                btnMouseControl2D.Text = "2D mouse control OFF";
            } else {
                statusControlMouse2D = true;
                btnMouseControl2D.Text = "2D mouse control ON";
            }
        }
        //Setăm variabila de stare pentru rotația în 3D a mouseului.
        private void setControlMouse3D(bool status) {
            if (status == false) {
                statusControlMouse3D = false;
                btnMouseControl3D.Text = "3D mouse control OFF";
            } else {
                statusControlMouse3D = true;
                btnMouseControl3D.Text = "3D mouse control ON";
            }
        }

        //Controlul mișcării setului de coordonate cu ajutorul mouseului (în plan 2D/3D)
        private void btnMouseControl2D_Click(object sender, EventArgs e) {
            if (statusControlMouse2D == true) {
                setControlMouse2D(false);
            } else {
                setControlMouse3D(false);
                setControlMouse2D(true);
            }
        }
        private void btnMouseControl3D_Click(object sender, EventArgs e) {
            if (statusControlMouse3D == true) {
                setControlMouse3D(false);
            } else {
                setControlMouse2D(false);
                setControlMouse3D(true);
            }
        }

        //Mișcarea lumii 3D cu ajutorul mouselui (click'n'drag de mouse).
        private void GlControl1_MouseMove(object sender, MouseEventArgs e) {
            if (statusMouseDown == true) {
                mousePos = new Point(e.X, e.Y);
                GlControl1.Invalidate();     //Forțează redesenarea întregului control OpenGL. Modificările vor fi luate în considerare (actualizare).
            }
        }
        private void GlControl1_MouseDown(object sender, MouseEventArgs e) {
            statusMouseDown = true;
        }
        private void GlControl1_MouseUp(object sender, MouseEventArgs e) {
            statusMouseDown = false;
        }


        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   CONTROL ILUMINARE
        //Setăm variabila de stare pentru iluminare.
        private void setIlluminationStatus(bool status) {
            if (status == false) {
                lightON = false;
                btnLights.Text = "Iluminare OFF";
            } else {
                lightON = true;
                btnLights.Text = "Iluminare ON";
            }
        }

        //Activăm/dezactivăm iluminarea.
        private void btnLights_Click(object sender, EventArgs e) {
            if (lightON == false) {
                setIlluminationStatus(true);
            } else {
                setIlluminationStatus(false);
            }
            GlControl1.Invalidate();
        }

        //Identifică numărul maxim de lumini pentru implementarea curentă a OpenGL.
        private void btnLightsNo_Click(object sender, EventArgs e) {
            int nr = GL.GetInteger(GetPName.MaxLights);
            MessageBox.Show("Nr. maxim de lumini pentru aceasta implementare OpenGL este <" + nr.ToString() + ">.");
        }

        //Setăm variabila de stare pentru sursa de lumină 0.
        private void setSource0Status(bool status) {
            if (status == false) {
                lightON_0 = false;
                btnLight0.Text = "Sursa 0 OFF";
            } else {
                lightON_0 = true;
                btnLight0.Text = "Sursa 0 ON";
            }
        }

        //Activăm/dezactivăm sursa 0 de iluminare (doar dacă iluminarea este activă).
        private void btnLight0_Click(object sender, EventArgs e) {
            if (lightON == true) {
                if (lightON_0 == false) {
                    setSource0Status(true);
                } else {
                    setSource0Status(false);
                }
                GlControl1.Invalidate();
            }
        }

        //Schimbăm poziția sursei 0 de iluminare după axele XYZ.
        private void setTrackLigh0Default() {
            trackLight0PositionX.Value = (int)valuesPosition0[0];
            trackLight0PositionY.Value = (int)valuesPosition0[1];
            trackLight0PositionZ.Value = (int)valuesPosition0[2];
        }
        private void trackLight0PositionX_Scroll(object sender, EventArgs e) {
            valuesPosition0[0] = trackLight0PositionX.Value;
            GlControl1.Invalidate();
        }
        private void trackLight0PositionY_Scroll(object sender, EventArgs e) {
            valuesPosition0[1] = trackLight0PositionY.Value;
            GlControl1.Invalidate();
        }
        private void trackLight0PositionZ_Scroll(object sender, EventArgs e) {
            valuesPosition0[2] = trackLight0PositionZ.Value;
            GlControl1.Invalidate();
        }

        //Schimbăm culoarea sursei de lumină 0 (ambiental) în domeniul RGB.
        private void setColorAmbientLigh0Default() {
            numericLight0Ambient_Red.Value = (decimal)valuesAmbient0[0];
            numericLight0Ambient_Green.Value = (decimal)valuesAmbient0[1];
            numericLight0Ambient_Blue.Value = (decimal)valuesAmbient0[2];
        }
        private void numericLight0Ambient_Red_ValueChanged(object sender, EventArgs e) {
            valuesAmbient0[0] = (float)numericLight0Ambient_Red.Value / 100;
            GlControl1.Invalidate();
        }
        private void numericLight0Ambient_Green_ValueChanged(object sender, EventArgs e) {
            valuesAmbient0[1] = (float)numericLight0Ambient_Green.Value / 100;
            GlControl1.Invalidate();
        }
        private void numericLight0Ambient_Blue_ValueChanged(object sender, EventArgs e) {
            valuesAmbient0[2] = (float)numericLight0Ambient_Blue.Value / 100;
            GlControl1.Invalidate();
        }

        //Schimbăm culoarea sursei de lumină 0 (difuză) în domeniul RGB.
        private void setColorDifuseLigh0Default() {
            numericLight0Difuse_Red.Value = (decimal)valuesDiffuse0[0];
            numericLight0Difuse_Green.Value = (decimal)valuesDiffuse0[1];
            numericLight0Difuse_Blue.Value = (decimal)valuesDiffuse0[2];
        }
        private void numericLight0Difuse_Red_ValueChanged(object sender, EventArgs e) {
            valuesDiffuse0[0] = (float)numericLight0Difuse_Red.Value / 100;
            GlControl1.Invalidate();
        }
        private void numericLight0Difuse_Green_ValueChanged(object sender, EventArgs e) {
            valuesDiffuse0[1] = (float)numericLight0Difuse_Green.Value / 100;
            GlControl1.Invalidate();
        }
        private void numericLight0Difuse_Blue_ValueChanged(object sender, EventArgs e) {
            valuesDiffuse0[2] = (float)numericLight0Difuse_Blue.Value / 100;
            GlControl1.Invalidate();
        }

        //Schimbăm culoarea sursei de lumină 0 (specular) în domeniul RGB.
        private void setColorSpecularLigh0Default() {
            numericLight0Specular_Red.Value = (decimal)valuesSpecular0[0];
            numericLight0Specular_Green.Value = (decimal)valuesSpecular0[1];
            numericLight0Specular_Blue.Value = (decimal)valuesSpecular0[2];
        }
        private void numericLight0Specular_Red_ValueChanged(object sender, EventArgs e) {
            valuesSpecular0[0] = (float)numericLight0Specular_Red.Value / 100;
            GlControl1.Invalidate();
        }
        private void numericLight0Specular_Green_ValueChanged(object sender, EventArgs e) {
            valuesSpecular0[1] = (float)numericLight0Specular_Green.Value / 100;
            GlControl1.Invalidate();
        }
        private void numericLight0Specular_Blue_ValueChanged(object sender, EventArgs e) {
            valuesSpecular0[2] = (float)numericLight0Specular_Blue.Value / 100;
            GlControl1.Invalidate();
        }

        //Resetare stare sursă de lumină nr. 0.
        private void setLight0Values() {
            for (int i = 0; i < valuesAmbientTemplate0.Length; i++) {
                valuesAmbient0[i] = valuesAmbientTemplate0[i];
            }
            for (int i = 0; i < valuesDiffuseTemplate0.Length; i++) {
                valuesDiffuse0[i] = valuesDiffuseTemplate0[i];
            }
            for (int i = 0; i < valuesPositionTemplate0.Length; i++) {
                valuesPosition0[i] = valuesPositionTemplate0[i];
            }
        }
        private void btnLight0Reset_Click(object sender, EventArgs e) {
            setLight0Values();
            setTrackLigh0Default();
            setColorAmbientLigh0Default();
            setColorDifuseLigh0Default();
            setColorSpecularLigh0Default();
            GlControl1.Invalidate();
        }

        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   CONTROL OBIECTE 3D
        //Setăm variabila de stare pentru afișarea/scunderea sistemului de coordonate.
        private void setControlAxe(bool status) {
            if (status == false) {
                statusControlAxe = false;
                btnShowAxes.Text = "Axe Oxyz OFF";
            } else {
                statusControlAxe = true;
                btnShowAxes.Text = "Axe Oxyz ON";
            }
        }

        //Controlul axelor de coordonate (ON/OFF).
        private void btnShowAxes_Click(object sender, EventArgs e) {
            if (statusControlAxe == true) {
                setControlAxe(false);
            } else {
                setControlAxe(true);
            }
            GlControl1.Invalidate();
        }

        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   EVENT HANDLERS STUB (pentru butoane din UI care nu mai sunt folosite)
        // Aceste metode sunt necesare pentru a evita erori de compilare când butoanele există în Designer.cs
        
        private void btnCubeQ_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnCubeT_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnResetObjects_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnTexQ_1_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnTexQ_2_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnTexT_1_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnTexT_2_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnReset_Tex1_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void btnReset_Tex2_Click(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void rbTexture0_CheckedChanged(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void radioButton2_CheckedChanged(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void rbColorWhite_CheckedChanged(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void rbColorRed_CheckedChanged(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }
        
        private void rbColorBlue_CheckedChanged(object sender, EventArgs e) {
            // Funcționalitate eliminată - nu mai este folosită pentru slot machine
        }

        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   ADMINISTRARE MOD 3D (METODA PRINCIPALĂ)
        private void GlControl1_Paint(object sender, PaintEventArgs e) {
            // Setăm fundalul scenei cu o culoare colorată (gradient de la mov la albastru)
            GL.ClearColor(Color.FromArgb(40, 20, 60));  // Mov închis pentru fundal (mai colorat decât alb)
            
            //Resetează buffer-ele la valori default.
            GL.Clear(ClearBufferMask.ColorBufferBit);
            GL.Clear(ClearBufferMask.DepthBufferBit);

            //Setări preliminară pentru mediul 3D - optimizate pentru slot machine.
            Matrix4 perspective = Matrix4.CreatePerspectiveFieldOfView((float)Math.PI / 4, (float)GlControl1.Width / GlControl1.Height, 0.1f, 1000f);
            Matrix4 lookat = Matrix4.LookAt(eyePosX, eyePosY, eyePosZ, 0, 0, 0, 0, 1, 0);
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadIdentity();
            GL.LoadMatrix(ref perspective);
            GL.MatrixMode(MatrixMode.Modelview);                                                             //Încărcarea modelului camerei.
            GL.LoadIdentity();
            GL.LoadMatrix(ref lookat);
            GL.Viewport(0, 0, GlControl1.Width, GlControl1.Height);                                         //Mărimea suprafeței randate (scena 3D este proiectată pe aceasta).
            GL.Enable(EnableCap.DepthTest);                                                                 //Corecții de adâncime.
            GL.DepthFunc(DepthFunction.Less);                                                               //Corecții de adâncime.

            // Dezactivăm iluminarea pentru slot machine (folosim culori directe)
            GL.Disable(EnableCap.Lighting);
            GL.Disable(EnableCap.Light0);

            //---------------------------
            //---------------------------
            //Texturare pentru slot machine.
            GL.Enable(EnableCap.Texture2D);
            GL.Hint(HintTarget.PerspectiveCorrectionHint, HintMode.Nicest);

            // Desenare slot machine
            if (slotTexturesLoaded) {
                DeseneazaSlotMachine();
            } else {
                LoadSlotTextures();
                DeseneazaSlotMachine();
            }

            //Limitează viteza de randare pentru a nu supraîncarca unitatea GPU (în caz contrar randarea se face cât de rapid este posibil, pe 100% din resurse). 
            //Dezavantajul este că o viteză prea mică poate afecta negativ cursivitatea animației!
            //GraphicsContext.CurrentContext.SwapInterval = 1;                                         //Testati cu valori din 10 in 10!!!
            //GraphicsContext.CurrentContext.VSync = True

            GlControl1.SwapBuffers();
        }



        //-----------------------------------------------------------------------------------------
        //-----------------------------------------------------------------------------------------
        //   SLOT MACHINE
        private void InitializeSlotMachine() {
            // Inițializare timer pentru animație slot machine
            slotTimer = new Timer();
            slotTimer.Interval = 500; // 0.5 secunde per ciclu
            slotTimer.Tick += SlotTimer_Tick;
        }

        private void LoadSlotTextures() {
            if (slotTexturesLoaded) return;

            int totalTextures = slotTextures.Length + 1;  // +1 pentru cadrul reel-ului
            int[] allTextures = new int[totalTextures];
            GL.GenTextures(totalTextures, allTextures);
            
            // Prima textură este pentru cadrul reel-ului
            reelFrameTexture = allTextures[0];
            
            // Restul sunt pentru simboluri
            for (int i = 0; i < slotTextures.Length; i++) {
                slotTextures[i] = allTextures[i + 1];
            }

            // Creăm textura pentru cadrul reel-ului (fundal albastru + bordură roșie)
            CreateReelFrameTexture(reelFrameTexture);

            // Creăm texturi pentru simboluri specifice ca în imagine
            CreateSlotTexture(slotTextures[0], 0, '7');  // Simbol 7 roșu
            CreateSlotTexture(slotTextures[1], 1, 'C');  // Cireșe
            CreateSlotTexture(slotTextures[2], 2, 'X');  // 10x
            CreateSlotTexture(slotTextures[3], 3, 'J');  // JACKPOT
            
            // Simboluri suplimentare pentru compatibilitate (A, D, E, F, G, K)
            char[] symbols = { 'A', 'D', 'E', 'F', 'G', 'K' };
            for (int i = 0; i < symbols.Length && (i + 4) < slotTextures.Length; i++) {
                CreateSlotTexture(slotTextures[i + 4], i + 4, symbols[i]);
            }

            slotTexturesLoaded = true;
        }

        private void CreateReelFrameTexture(int textureId) {
            // Creăm textura pentru cadrul reel-ului: fundal colorat cu gradient și bordură strălucitoare
            int size = 256;
            Bitmap bmp = new Bitmap(size, size);
            Graphics g = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Gradient colorat pentru fundal (de la cyan la albastru)
            using (System.Drawing.Drawing2D.LinearGradientBrush gradientBrush = 
                new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Point(0, 0), 
                    new Point(size, size),
                    Color.FromArgb(100, 200, 255),  // Cyan deschis
                    Color.FromArgb(70, 130, 200)))  // Albastru
            {
                g.FillRectangle(gradientBrush, 0, 0, size, size);
            }

            // Bordură strălucitoare (auriu/portocaliu)
            int borderWidth = 5;
            Color borderColor = Color.FromArgb(255, 200, 0);  // Auriu strălucitor
            using (Pen pen = new Pen(borderColor, borderWidth)) {
                g.DrawRectangle(pen, borderWidth / 2, borderWidth / 2, 
                    size - borderWidth, size - borderWidth);
            }

            // Highlight pe partea superioară (efect de iluminare)
            using (System.Drawing.Drawing2D.LinearGradientBrush highlightBrush = 
                new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Point(0, 0), 
                    new Point(0, size / 3),
                    Color.FromArgb(150, 255, 255, 255),  // Alb semi-transparent
                    Color.FromArgb(0, 255, 255, 255)))  // Transparent
            {
                g.FillRectangle(highlightBrush, borderWidth, borderWidth, 
                    size - 2 * borderWidth, size / 3);
            }

            g.Dispose();

            // Încărcăm textura în OpenGL
            LoadBitmapAsTexture(textureId, bmp);
            bmp.Dispose();
        }

        private void CreateSlotTexture(int textureId, int symbolIndex, char symbol) {
            int size = 256;
            Bitmap bmp = new Bitmap(size, size);
            Graphics g = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Fundal transparent pentru simboluri
            g.Clear(Color.Transparent);

            // Desenăm simbolul în funcție de tip
            switch (symbol) {
                case '7':
                    // Simbol 7 roșu mare (ca în imagine)
                    using (Font font = new Font("Arial", size * 0.7f, FontStyle.Bold)) {
                        using (SolidBrush brush = new SolidBrush(Color.Red)) {
                            g.DrawString("7", font, brush,
                                new RectangleF(0, 0, size, size),
                                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                        }
                    }
                    break;

                case 'C':
                    // Cireșe (două cireșe roșii cu frunze verzi)
                    DrawCherries(g, size);
                    break;

                case 'X':
                    // Simbol 10x (oval negru cu text roșu și contur argintiu)
                    Draw10XSymbol(g, size);
                    break;

                case 'J':
                    // JACKPOT text
                    using (Font font = new Font("Arial", size * 0.25f, FontStyle.Bold)) {
                        using (SolidBrush brush = new SolidBrush(Color.Gold)) {
                            g.DrawString("JACKPOT", font, brush,
                                new RectangleF(0, 0, size, size),
                                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                        }
                    }
                    break;

                default:
                    // Simboluri generice colorate
                    Color[] colors = { 
                        Color.Red, Color.Blue, Color.Green, Color.Yellow,
                        Color.Orange, Color.Purple, Color.Cyan, Color.Magenta
                    };
                    using (Font font = new Font("Arial", size * 0.5f, FontStyle.Bold)) {
                        using (SolidBrush brush = new SolidBrush(colors[symbolIndex % colors.Length])) {
                            g.DrawString(symbol.ToString(), font, brush,
                                new RectangleF(0, 0, size, size),
                                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                        }
                    }
                    break;
            }

            g.Dispose();
            LoadBitmapAsTexture(textureId, bmp);
            bmp.Dispose();
        }

        private void DrawCherries(Graphics g, int size) {
            // Desenăm două cireșe roșii cu frunze verzi
            int cherrySize = size / 4;
            int offsetY = size / 4;
            
            // Prima cireșe (sus)
            int x1 = size / 3;
            int y1 = offsetY;
            using (SolidBrush brush = new SolidBrush(Color.Red)) {
                g.FillEllipse(brush, x1, y1, cherrySize, cherrySize);
            }
            
            // A doua cireșe (jos)
            int x2 = size * 2 / 3;
            int y2 = size * 2 / 3;
            using (SolidBrush brush = new SolidBrush(Color.Red)) {
                g.FillEllipse(brush, x2 - cherrySize, y2, cherrySize, cherrySize);
            }
            
            // Frunze verzi
            using (SolidBrush brush = new SolidBrush(Color.Green)) {
                g.FillEllipse(brush, x1 + cherrySize / 3, y1 - cherrySize / 2, cherrySize / 2, cherrySize / 2);
                g.FillEllipse(brush, x2 - cherrySize / 3, y2 - cherrySize / 2, cherrySize / 2, cherrySize / 2);
            }
        }

        private void Draw10XSymbol(Graphics g, int size) {
            // Desenăm un oval negru cu text "10x" roșu și contur argintiu
            int margin = size / 8;
            
            // Oval negru
            using (SolidBrush brush = new SolidBrush(Color.Black)) {
                g.FillEllipse(brush, margin, margin, size - 2 * margin, size - 2 * margin);
            }
            
            // Contur argintiu
            using (Pen pen = new Pen(Color.Silver, 3)) {
                g.DrawEllipse(pen, margin, margin, size - 2 * margin, size - 2 * margin);
            }
            
            // Text "10x" roșu
            using (Font font = new Font("Arial", size * 0.3f, FontStyle.Bold)) {
                using (SolidBrush brush = new SolidBrush(Color.Red)) {
                    g.DrawString("10x", font, brush,
                        new RectangleF(0, 0, size, size),
                        new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                }
            }
        }

        private void LoadBitmapAsTexture(int textureId, Bitmap bmp) {
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height),
                ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

            GL.BindTexture(TextureTarget.Texture2D, textureId);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba,
                bmp.Width, bmp.Height, 0, OpenTK.Graphics.OpenGL.PixelFormat.Bgra,
                PixelType.UnsignedByte, data.Scan0);

            bmp.UnlockBits(data);

            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        }

        private void DeseneazaSlotMachine() {
            // Activăm blending pentru transparență
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
            
            GL.Color3(Color.White);

            // Poziționăm sloturile în centrul scenei
            GL.PushMatrix();
            GL.Translate(0, 0, 0);

            float slotWidth = 4.0f;
            float slotHeight = 6.0f;
            float spacing = 1.5f;
            float startX = -(slotWidth * 1.5f + spacing);
            float frameOffset = 0.15f;  // Offset pentru cadru (mai mare pentru aspect mai bun)
            // float paylineY = 0.0f;  // Poziția liniei de plată (centru) - nefolosită când payline este ascunsă

            // Desenăm fundalul mașinii de sloturi (panou metalic)
            DeseneazaFundalSlotMachine(slotWidth, slotHeight, spacing, startX);

            // Desenăm cele 3 reel-uri
            for (int i = 0; i < 3; i++) {
                float x = startX + i * (slotWidth + spacing);
                
                GL.PushMatrix();
                GL.Translate(x, 0, 0);

                // Desenăm umbra reel-ului (pentru efect 3D)
                DeseneazaUmbraReel(slotWidth, slotHeight, frameOffset);

                // Desenăm cadrul reel-ului (fundal albastru cu bordură roșie)
                GL.BindTexture(TextureTarget.Texture2D, reelFrameTexture);
                GL.Color3(Color.White);
                
                GL.Begin(PrimitiveType.Quads);
                // Coordonate textură inversate pe Y (OpenGL are originea în stânga-jos, Bitmap în stânga-sus)
                GL.TexCoord2(0.0, 1.0);  // Stânga-jos textură = stânga-sus Bitmap
                GL.Vertex3(-slotWidth / 2 - frameOffset, -slotHeight / 2 - frameOffset, 0.01f);
                GL.TexCoord2(1.0, 1.0);  // Dreapta-jos textură = dreapta-sus Bitmap
                GL.Vertex3(slotWidth / 2 + frameOffset, -slotHeight / 2 - frameOffset, 0.01f);
                GL.TexCoord2(1.0, 0.0);  // Dreapta-sus textură = dreapta-jos Bitmap
                GL.Vertex3(slotWidth / 2 + frameOffset, slotHeight / 2 + frameOffset, 0.01f);
                GL.TexCoord2(0.0, 0.0);  // Stânga-sus textură = stânga-jos Bitmap
                GL.Vertex3(-slotWidth / 2 - frameOffset, slotHeight / 2 + frameOffset, 0.01f);
                GL.End();

                // Desenăm simbolul curent (pe fundalul cadrului)
                if (currentSlotSymbols[i] < slotTextures.Length) {
                    GL.BindTexture(TextureTarget.Texture2D, slotTextures[currentSlotSymbols[i]]);
                    
                    // Efecte de culoare colorate în loc de alb
                    if (!isSpinning || cyclesRemaining == 0) {
                        // Când se oprește - culori vibrante diferite pentru fiecare slot
                        float[] colors = {
                            1.0f, 0.8f, 0.2f,   // Slot 1: Auriu/portocaliu
                            0.3f, 0.9f, 1.0f,   // Slot 2: Cyan/albastru deschis
                            1.0f, 0.4f, 0.8f    // Slot 3: Roz/mov
                        };
                        int colorIndex = i * 3;
                        GL.Color3(colors[colorIndex], colors[colorIndex + 1], colors[colorIndex + 2]);
                    } else {
                        // Efect de "flash" colorat în timpul rotirii
                        float time = DateTime.Now.Millisecond * 0.01f;
                        float flash = 0.6f + 0.4f * (float)Math.Sin(time);
                        // Culori diferite pentru fiecare slot în timpul rotirii
                        float r = 0.5f + 0.5f * (float)Math.Sin(time + i * 2.0f);
                        float g = 0.5f + 0.5f * (float)Math.Sin(time + i * 2.0f + 2.0f);
                        float b = 0.5f + 0.5f * (float)Math.Sin(time + i * 2.0f + 4.0f);
                        GL.Color3(r * flash, g * flash, b * flash);
                    }
                    
                    // Simbolul este puțin mai mic decât cadrul
                    float symbolMargin = 0.35f;
                    
                    GL.Begin(PrimitiveType.Quads);
                    // Coordonate textură inversate pe Y pentru simboluri
                    GL.TexCoord2(0.0, 1.0);  // Stânga-jos textură
                    GL.Vertex3(-slotWidth / 2 + symbolMargin, -slotHeight / 2 + symbolMargin, 0.02f);
                    GL.TexCoord2(1.0, 1.0);  // Dreapta-jos textură
                    GL.Vertex3(slotWidth / 2 - symbolMargin, -slotHeight / 2 + symbolMargin, 0.02f);
                    GL.TexCoord2(1.0, 0.0);  // Dreapta-sus textură
                    GL.Vertex3(slotWidth / 2 - symbolMargin, slotHeight / 2 - symbolMargin, 0.02f);
                    GL.TexCoord2(0.0, 0.0);  // Stânga-sus textură
                    GL.Vertex3(-slotWidth / 2 + symbolMargin, slotHeight / 2 - symbolMargin, 0.02f);
                    GL.End();
                }

                // Desenăm highlight pe cadru (efect de strălucire)
                DeseneazaHighlightReel(slotWidth, slotHeight, frameOffset);

                GL.PopMatrix();
            }

            // Desenăm linia de plată (payline) - linie orizontală prin centru
            // LINIA DE PLATĂ ESTE ASCUNSĂ - decomentează linia de mai jos pentru a o activa
            // DeseneazaPayline(slotWidth, slotHeight, spacing, startX, paylineY);

            GL.PopMatrix();
        }

        private void DeseneazaFundalSlotMachine(float slotWidth, float slotHeight, float spacing, float startX) {
            // Desenăm un panou colorat cu gradient în spatele reel-urilor
            GL.Disable(EnableCap.Texture2D);
            
            float panelWidth = (slotWidth * 3) + (spacing * 2) + 2.0f;
            float panelHeight = slotHeight + 1.0f;
            
            // Gradient de la mov închis la albastru închis
            float centerY = 0.0f;
            
            // Partea de sus - mov închis
            GL.Color3(0.25f, 0.15f, 0.35f);  // Mov închis
            GL.Begin(PrimitiveType.Quads);
            GL.Vertex3(startX - 0.5f, centerY, -0.5f);
            GL.Vertex3(startX + panelWidth - 0.5f, centerY, -0.5f);
            GL.Vertex3(startX + panelWidth - 0.5f, panelHeight / 2, -0.5f);
            GL.Vertex3(startX - 0.5f, panelHeight / 2, -0.5f);
            GL.End();
            
            // Partea de jos - albastru închis
            GL.Color3(0.15f, 0.25f, 0.4f);  // Albastru închis
            GL.Begin(PrimitiveType.Quads);
            GL.Vertex3(startX - 0.5f, -panelHeight / 2, -0.5f);
            GL.Vertex3(startX + panelWidth - 0.5f, -panelHeight / 2, -0.5f);
            GL.Vertex3(startX + panelWidth - 0.5f, centerY, -0.5f);
            GL.Vertex3(startX - 0.5f, centerY, -0.5f);
            GL.End();
            
            // Bordură strălucitoare pe margini
            GL.Color3(0.4f, 0.3f, 0.6f);  // Mov deschis pentru bordură
            GL.LineWidth(2.0f);
            GL.Begin(PrimitiveType.LineLoop);
            GL.Vertex3(startX - 0.5f, -panelHeight / 2, -0.4f);
            GL.Vertex3(startX + panelWidth - 0.5f, -panelHeight / 2, -0.4f);
            GL.Vertex3(startX + panelWidth - 0.5f, panelHeight / 2, -0.4f);
            GL.Vertex3(startX - 0.5f, panelHeight / 2, -0.4f);
            GL.End();
            
            GL.Enable(EnableCap.Texture2D);
        }

        private void DeseneazaUmbraReel(float slotWidth, float slotHeight, float frameOffset) {
            GL.Disable(EnableCap.Texture2D);
            GL.Color4(0.0f, 0.0f, 0.0f, 0.3f);  // Umbră semi-transparentă
            
            float shadowOffset = 0.1f;
            float shadowDepth = -0.05f;
            
            GL.Begin(PrimitiveType.Quads);
            GL.Vertex3(-slotWidth / 2 - frameOffset + shadowOffset, -slotHeight / 2 - frameOffset - shadowOffset, shadowDepth);
            GL.Vertex3(slotWidth / 2 + frameOffset + shadowOffset, -slotHeight / 2 - frameOffset - shadowOffset, shadowDepth);
            GL.Vertex3(slotWidth / 2 + frameOffset + shadowOffset, slotHeight / 2 + frameOffset - shadowOffset, shadowDepth);
            GL.Vertex3(-slotWidth / 2 - frameOffset + shadowOffset, slotHeight / 2 + frameOffset - shadowOffset, shadowDepth);
            GL.End();
            
            GL.Enable(EnableCap.Texture2D);
        }

        private void DeseneazaHighlightReel(float slotWidth, float slotHeight, float frameOffset) {
            GL.Disable(EnableCap.Texture2D);
            // Highlight colorat (cyan/albastru deschis) în loc de alb
            GL.Color4(0.3f, 0.7f, 1.0f, 0.25f);  // Cyan/albastru deschis semi-transparent
            
            // Highlight pe partea de sus (efect de iluminare)
            GL.Begin(PrimitiveType.Quads);
            GL.Vertex3(-slotWidth / 2 - frameOffset, slotHeight / 2 + frameOffset - 0.2f, 0.03f);
            GL.Vertex3(slotWidth / 2 + frameOffset, slotHeight / 2 + frameOffset - 0.2f, 0.03f);
            GL.Vertex3(slotWidth / 2 + frameOffset, slotHeight / 2 + frameOffset, 0.03f);
            GL.Vertex3(-slotWidth / 2 - frameOffset, slotHeight / 2 + frameOffset, 0.03f);
            GL.End();
            
            GL.Enable(EnableCap.Texture2D);
        }

        private void DeseneazaPayline(float slotWidth, float slotHeight, float spacing, float startX, float paylineY) {
            GL.Disable(EnableCap.Texture2D);
            GL.LineWidth(2.0f);
            
            // Linia de plată - linie galbenă/aurie strălucitoare
            GL.Color3(1.0f, 0.84f, 0.0f);  // Auriu
            
            float lineStartX = startX - 0.3f;
            float lineEndX = startX + (slotWidth * 3) + (spacing * 2) + 0.3f;
            
            GL.Begin(PrimitiveType.Lines);
            GL.Vertex3(lineStartX, paylineY, 0.1f);
            GL.Vertex3(lineEndX, paylineY, 0.1f);
            GL.End();
            
            // Săgeți la capetele liniei
            float arrowSize = 0.2f;
            GL.Begin(PrimitiveType.Triangles);
            // Săgeată stânga
            GL.Vertex3(lineStartX, paylineY, 0.1f);
            GL.Vertex3(lineStartX + arrowSize, paylineY - arrowSize, 0.1f);
            GL.Vertex3(lineStartX + arrowSize, paylineY + arrowSize, 0.1f);
            // Săgeată dreapta
            GL.Vertex3(lineEndX, paylineY, 0.1f);
            GL.Vertex3(lineEndX - arrowSize, paylineY - arrowSize, 0.1f);
            GL.Vertex3(lineEndX - arrowSize, paylineY + arrowSize, 0.1f);
            GL.End();
            
            GL.Enable(EnableCap.Texture2D);
        }

        private void btnTrage_Click(object sender, EventArgs e) {
            if (isSpinning) return; // Nu permite o nouă tragere dacă se rulează deja
            if (credits < currentBet) {
                MessageBox.Show($"Nu ai suficiente credite! Ai {credits}, dar ai nevoie de {currentBet}.", "Credite insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Scădem pariul
            credits -= currentBet;
            UpdateCreditsDisplay();

            totalCycles = (int)numericSlotCycles.Value;
            cyclesRemaining = totalCycles;
            isSpinning = true;
            btnTrage.Enabled = false;

            // Generăm simbolurile finale random din reel-uri
            // Notă: LReel, CReel, RReel conțin caracterele originale (A, C, D, etc.)
            // Trebuie să le convertim la indexurile noilor simboluri
            char symbolL = LReel[random.Next(0, LReel.Length)];
            char symbolC = CReel[random.Next(0, CReel.Length)];
            char symbolR = RReel[random.Next(0, RReel.Length)];
            
            finalSlotSymbols[0] = GetSymbolIndex(symbolL);
            finalSlotSymbols[1] = GetSymbolIndex(symbolC);
            finalSlotSymbols[2] = GetSymbolIndex(symbolR);

            // Pornim timer-ul
            slotTimer.Start();
        }

        private int GetSymbolIndex(char symbol) {
            // Mapăm simbolurile la indexurile noilor texturi
            switch (symbol) {
                case '7': return 0;  // Simbol 7
                case 'C': return 1;  // Cireșe
                case 'X': return 2;  // 10x
                case 'J': return 3;  // JACKPOT
                case 'A': return 4;
                case 'D': return 5;
                case 'E': return 6;
                case 'F': return 7;
                case 'G': return 8;
                case 'K': return 9;
                default: return 0;
            }
        }

        private char GetSymbolFromIndex(int index) {
            char[] symbols = { '7', 'C', 'X', 'J', 'A', 'D', 'E', 'F', 'G', 'K' };
            if (index >= 0 && index < symbols.Length) return symbols[index];
            return '7';
        }

        private void SlotTimer_Tick(object sender, EventArgs e) {
            if (cyclesRemaining > 0) {
                // Schimbăm simbolurile random pentru efect de rotire
                // Folosim doar simbolurile disponibile (0-9, unde 0-3 sunt 7, cireșe, 10x, JACKPOT)
                for (int i = 0; i < 3; i++) {
                    currentSlotSymbols[i] = random.Next(0, Math.Min(slotTextures.Length, 10));
                }
                cyclesRemaining--;
                GlControl1.Invalidate();
            } else {
                // Oprire rotire - setăm simbolurile finale
                slotTimer.Stop();
                for (int i = 0; i < 3; i++) {
                    // Asigurăm că indexul este valid
                    currentSlotSymbols[i] = Math.Min(finalSlotSymbols[i], slotTextures.Length - 1);
                }
                isSpinning = false;
                btnTrage.Enabled = true;
                GlControl1.Invalidate();

                // Verificăm dacă utilizatorul a câștigat
                VerificaCastig();
            }
        }

        private void VerificaCastig() {
            char symbol1 = GetSymbolFromIndex(finalSlotSymbols[0]);
            char symbol2 = GetSymbolFromIndex(finalSlotSymbols[1]);
            char symbol3 = GetSymbolFromIndex(finalSlotSymbols[2]);

            int winAmount = 0;

            // Verificăm bonus-urile (mini, minor, major)
            int mini = random.Next(0, 101);
            int minor = random.Next(0, 151);
            int major = random.Next(0, 201);

            if (mini >= 100) {
                winAmount = 10000;
                labelSlotResult.Text = $"CÂȘTIGAT MINI! +{winAmount} credite!";
                labelSlotResult.ForeColor = Color.Gold;
            } else if (minor >= 150) {
                winAmount = 100000;
                labelSlotResult.Text = $"CÂȘTIGAT MINOR! +{winAmount} credite!";
                labelSlotResult.ForeColor = Color.Gold;
            } else if (major >= 200) {
                winAmount = 1000000;
                labelSlotResult.Text = $"CÂȘTIGAT MAJOR! +{winAmount} credite!";
                labelSlotResult.ForeColor = Color.Gold;
            } else {
                // Verificăm combinațiile normale (ca în codul C++)
                winAmount = CalculateWin(symbol1, symbol2, symbol3);
            }

            if (winAmount > 0) {
                credits += winAmount;
                UpdateCreditsDisplay();
                if (winAmount < 10000) {
                    labelSlotResult.Text = $"CÂȘTIGAT! +{winAmount} credite!";
                    labelSlotResult.ForeColor = Color.Green;
                }
            } else {
                labelSlotResult.Text = "PIERDUT";
                labelSlotResult.ForeColor = Color.Red;
            }

            if (credits <= 0) {
                labelSlotResult.Text = "NU MAI AI CREDITE!";
                labelSlotResult.ForeColor = Color.Red;
                btnTrage.Enabled = false;
            }
        }

        private int CalculateWin(char s1, char s2, char s3) {
            int baseWin = CalculateBaseWin(s1, s2, s3);

            // Ajustăm câștigul în funcție de pariul curent
            if (currentBet == 100) {
                // Logica pentru bet 100 (spinTwo)
                if (s1 == 'D' && s2 == 'D' && s3 == 'D') return 175;
                if (s1 == 'A' && s2 == 'A' && s3 == 'A') return 3000;
                if (s1 == 'A' && s2 == 'A' && s3 == 'K') return 2500;
                if (s1 == 'G' && s2 == 'G' && s3 == 'G') return 2750;
                if (s1 == 'E' && s2 == 'E' && s3 == 'E') return 125;
                if (s1 == 'K' && s2 == 'K' && s3 == 'K') return 1550;
                if (s1 == 'C' && s2 == 'C' && s3 == 'C') return 175;
                if (s1 == 'F' && s2 == 'F' && s3 == 'E') return 110;
                if (s1 == 'K' && s2 == 'K' && s3 == 'C') return 2000;
                return baseWin * 2; // Dublăm pentru bet 100
            } else if (currentBet == 150) {
                return baseWin * 3; // Triple pentru bet 150
            } else if (currentBet == 200) {
                return baseWin * 4; // Quadruple pentru bet 200
            }

            return baseWin;
        }

        private void groupBoxSlotMachine_Enter(object sender, EventArgs e)
        {

        }

        private int CalculateBaseWin(char s1, char s2, char s3) {
            // Logica de câștig bazată pe codul C++ (spinOne pentru bet 50)
            if (s1 == 'D' && s2 == 'D' && s3 == 'D') return 75;
            if (s1 == 'F' && s2 == 'F' && s3 == 'F') return 10;
            if (s1 == 'A' && s2 == 'A' && s3 == 'A') return 2000;
            if (s1 == 'A' && s2 == 'A' && s3 == 'K') return 1500;
            if (s1 == 'G' && s2 == 'G' && s3 == 'G') return 1750;
            if (s1 == 'E' && s2 == 'E' && s3 == 'E') return 25;
            if (s1 == 'K' && s2 == 'K' && s3 == 'K') return 1550;
            if (s1 == 'C' && s2 == 'C' && s3 == 'C') return 75;
            if (s1 == 'F' && s2 == 'F' && s3 == 'E') return 10;
            if (s1 == 'G' && s2 == 'G' && s3 == 'A') return 50;
            if (s1 == 'E' && s2 == 'E' && s3 == 'F') return 50;
            if (s1 == 'K' && s2 == 'K' && s3 == 'A') return 50;
            if (s1 == 'K' && s2 == 'K' && s3 == 'C') return 1000;
            if (s1 == 'C' && s2 == 'C' && s3 == 'D') return 50;
            return 0;
        }

        private void UpdateCreditsDisplay() {
            numericCredits.Value = credits;
        }

        private void numericCredits_ValueChanged(object sender, EventArgs e) {
            credits = (int)numericCredits.Value;
        }

        private void comboBet_SelectedIndexChanged(object sender, EventArgs e) {
            if (comboBet.SelectedIndex >= 0 && comboBet.SelectedIndex < betAmounts.Length) {
                currentBet = betAmounts[comboBet.SelectedIndex];
            }
        }
    }
}
