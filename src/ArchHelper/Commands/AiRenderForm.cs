using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Autodesk.Revit.DB;
using View = Autodesk.Revit.DB.View;
using Form = System.Windows.Forms.Form;
using Color = System.Drawing.Color;
using Control = System.Windows.Forms.Control;

namespace ArchHelper.Commands
{
    /// <summary>
    /// AI Render oynasi — KS_Plugin AI Render ko'rinishida:
    /// Prompt, AI Engine, Render Style, Geometry Mode va Interior / Exterior / Floor Plan
    /// bo'limlari. Render bosilganda faol ko'rinish rasmi olinadi, AI uni qayta ishlaydi
    /// va natija yangi Drafting View ga rasm bo'lib qo'yiladi.
    /// </summary>
    public class AiRenderForm : Form
    {
        private readonly Autodesk.Revit.UI.UIDocument _ui;
        private readonly Document _doc;
        private readonly View _activeView;

        private readonly TextBox _prompt = new TextBox();
        private readonly ComboBox _cmbEngine = new ComboBox();
        private readonly ComboBox _cmbStyle = new ComboBox();
        private readonly ComboBox _cmbGeometry = new ComboBox();
        private readonly TabControl _tabs = new TabControl();

        private readonly ComboBox _cmbRoomType = new ComboBox();
        private readonly ComboBox _cmbRoomStyle = new ComboBox();
        private readonly Label _lblStyleDesc = new Label();
        private readonly ComboBox _cmbLight = new ComboBox();
        private readonly ComboBox _cmbAmbience = new ComboBox();
        private readonly ComboBox _cmbFurnishing = new ComboBox();

        private readonly ComboBox _cmbExtCamera = new ComboBox();
        private readonly ComboBox _cmbExtSite = new ComboBox();
        private readonly ComboBox _cmbExtTime = new ComboBox();
        private readonly ComboBox _cmbExtWeather = new ComboBox();

        private readonly ComboBox _cmbPlanMode = new ComboBox();
        private readonly ComboBox _cmbPlanStyle = new ComboBox();
        private readonly ComboBox _cmbPlanColor = new ComboBox();
        private readonly ComboBox _cmbPlanView = new ComboBox();
        private readonly ComboBox _cmbPlanWall = new ComboBox();

        private readonly Button _buttonOk = new Button();

        private CancellationTokenSource? _cancel;
        private bool _busy;

        public string ResultViewName { get; private set; } = string.Empty;

        public AiRenderForm(Autodesk.Revit.UI.UIDocument ui)
        {
            _ui = ui;
            _doc = ui.Document;
            _activeView = ui.ActiveView;

            Text = "AI Render v4.4 — Settings";
            Size = new Size(500, 560);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 9F);

            BuildUi();

            FormClosing += (sender, e) => CancelRender();
        }

        // ------------------------------------------------------------------ ko'rinish

        private void BuildUi()
        {
            Label label = new Label
            {
                Left = 15,
                Top = 10,
                Text = "Prompt (style, materials, colors) in any language:",
                Width = 450,
            };

            _prompt.Left = 15;
            _prompt.Top = 30;
            _prompt.Width = 450;
            _prompt.Height = 45;
            _prompt.Multiline = true;

            Label label2 = new Label
            {
                Left = 15,
                Top = 85,
                Text = "AI Engine:",
                Width = 140,
            };

            _cmbEngine.Left = 15;
            _cmbEngine.Top = 105;
            _cmbEngine.Width = 140;
            _cmbEngine.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbEngine.Items.AddRange(new object[] { "Fast", "Ultra" });
            _cmbEngine.SelectedIndex = 0;

            Label label3 = new Label
            {
                Left = 170,
                Top = 85,
                Text = "Render Style:",
                Width = 140,
            };

            _cmbStyle.Left = 170;
            _cmbStyle.Top = 105;
            _cmbStyle.Width = 140;
            _cmbStyle.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStyle.Items.AddRange(new object[]
            {
                "photoreal", "cgi_render", "freehand_sketch", "clay_model",
                "illustration", "watercolor", "cad", "raw",
            });
            _cmbStyle.SelectedIndex = 0;

            Label label4 = new Label
            {
                Left = 325,
                Top = 85,
                Text = "Geometry Mode:",
                Width = 140,
            };

            _cmbGeometry.Left = 325;
            _cmbGeometry.Top = 105;
            _cmbGeometry.Width = 140;
            _cmbGeometry.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbGeometry.Items.AddRange(new object[] { "precise", "creative" });
            _cmbGeometry.SelectedIndex = 0;

            _tabs.Left = 15;
            _tabs.Top = 150;
            _tabs.Width = 450;
            _tabs.Height = 270;

            TabPage tabInterior = new TabPage("Interior");
            TabPage tabExterior = new TabPage("Exterior");
            TabPage tabPlan = new TabPage("Floor Plan");

            // ---------------- Interior
            Label label5 = new Label { Left = 10, Top = 15, Text = "Room Type:", Width = 200 };

            _cmbRoomType.Left = 10;
            _cmbRoomType.Top = 35;
            _cmbRoomType.Width = 200;
            _cmbRoomType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbRoomType.Items.AddRange(new object[]
            {
                "Auto", "Living room", "Bedroom", "Kitchen", "Bathroom", "Dining room",
                "Home office", "Study room", "Dressing Room", "Toilet", "Loft", "Office",
                "Meeting room", "Coworking space", "Reception", "Hotel lobby", "Hotel room",
                "Hotel bathroom", "Coffee shop", "Restaurant", "Clothing store", "Fitness gym",
                "Workshop", "Gaming room", "Auditorium", "Classroom", "Lecture Hall",
            });
            _cmbRoomType.SelectedIndex = 0;

            Label label6 = new Label { Left = 230, Top = 15, Text = "Interior Style:", Width = 200 };

            _cmbRoomStyle.Left = 230;
            _cmbRoomStyle.Top = 35;
            _cmbRoomStyle.Width = 200;
            _cmbRoomStyle.DropDownStyle = ComboBoxStyle.DropDownList;

            Dictionary<string, string> styleDocs = new Dictionary<string, string>
            {
                { "Auto", "AI automatically analyzes your prompt and source image to select the most suitable lighting, materials, and overall aesthetic." },
                { "Modern", "Clean architectural lines, neutral color palettes, and highly functional design." },
                { "Minimalist", "Strict geometric forms, monochrome palettes, and hidden storage solutions." },
                { "Contemporary", "Trendy, fluid, and comfortable aesthetic that reflects current design trends." },
                { "Warm & Cozy", "Soft layered textiles, warm ambient lighting, and an inviting atmosphere." },
                { "IKEA", "Practical, accessible, and highly functional Scandinavian-inspired vibe." },
                { "Industrial", "Exposed pipes, raw brick walls, concrete floors, and dark metal accents." },
                { "Midcentury modern", "Retro 50s-60s vibe featuring iconic tapered legs, organic shapes." },
                { "Japandi", "Japanese minimalist elegance meets Nordic functionality." },
                { "Neoclassic", "Light classic look blending traditional elegance with modern comfort." },
                { "Luxurious", "Premium materials like polished marble, rich brass, and velvet." },
                { "Coastal", "Light, airy, and breezy vibe inspired by the ocean." },
                { "Mediterranean", "Warm earthy tones, terracotta tiles, arched doorways." },
                { "Rustic", "Rough unfinished wood, exposed natural stone, and organic brutality." },
                { "Boho-chic", "Eclectic and free-spirited mix of lush indoor plants, macrame, vintage rugs." },
                { "Eclectic", "A highly personalized, curated mix of different historical eras and styles." },
                { "Zen", "Peaceful, highly balanced environment focused on natural elements." },
                { "Biophilic", "Seamless integration of nature with indoor spaces." },
                { "Wabi-sabi", "Finding beauty in imperfection. Highlights textured raw plaster." },
                { "Vintage", "Celebrates nostalgia with curated antiques, retro detailing." },
                { "Shabby Chic", "Romantic and soft aesthetic featuring aged, distressed vintage furniture." },
                { "Art Deco", "1920s Great Gatsby glamour featuring strict geometric patterns." },
                { "Bauhaus", "Form strictly follows function. Features primary color accents." },
                { "Art Nouveau", "Inspired by nature's curves. Features intricate floral ornaments." },
                { "Maximalist", "More is more. Vibrant clashing colors, abundant decorative objects." },
                { "Tropical", "Exotic indoor plants, woven rattan furniture, highly saturated colors." },
                { "Tribal", "Deep earthy colors mixed with striking ethnic geometric patterns." },
                { "Medieval", "Heavy stone walls, dark solid wood beams, forged iron details." },
                { "Baroque", "Dramatic, highly luxurious, and theatrical." },
                { "Pharaonic", "Ancient Egyptian motifs, monumental scale, golden sand tones." },
                { "Futuristic", "Sci-fi inspired aesthetics utilizing advanced smart glass." },
                { "Cyberpunk", "High-tech dystopian elements, neon pink and blue lighting." },
                { "Halloween", "Dark, moody thematic decor enhanced with autumn leaves." },
                { "Christmas", "Warm festive decor featuring glowing string lights, rich red and green." },
            };

            foreach (string key in styleDocs.Keys)
            {
                _cmbRoomStyle.Items.Add(key);
            }

            _cmbRoomStyle.SelectedIndex = 0;

            _lblStyleDesc.Left = 10;
            _lblStyleDesc.Top = 65;
            _lblStyleDesc.Width = 420;
            _lblStyleDesc.Height = 60;
            _lblStyleDesc.ForeColor = Color.DimGray;
            _lblStyleDesc.Font = new Font("Segoe UI", 8F, FontStyle.Italic);
            _lblStyleDesc.Text = styleDocs["Auto"];

            _cmbRoomStyle.SelectedIndexChanged += (sender, e) =>
            {
                string? selected = _cmbRoomStyle.SelectedItem?.ToString();
                if (selected is not null && styleDocs.TryGetValue(selected, out string? desc))
                {
                    _lblStyleDesc.Text = desc;
                }
            };

            Label label7 = new Label { Left = 10, Top = 130, Text = "Lighting:", Width = 200 };

            _cmbLight.Left = 10;
            _cmbLight.Top = 150;
            _cmbLight.Width = 200;
            _cmbLight.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLight.Items.AddRange(new object[] { "auto", "natural", "artificial", "mixed", "off" });
            _cmbLight.SelectedIndex = 0;

            Label label8 = new Label { Left = 230, Top = 130, Text = "Ambience:", Width = 200 };

            _cmbAmbience.Left = 230;
            _cmbAmbience.Top = 150;
            _cmbAmbience.Width = 200;
            _cmbAmbience.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbAmbience.Items.AddRange(new object[] { "auto", "daylight", "golden_hour", "night" });
            _cmbAmbience.SelectedIndex = 0;

            Label label9 = new Label { Left = 10, Top = 190, Text = "Furnishing Level:", Width = 200 };

            _cmbFurnishing.Left = 10;
            _cmbFurnishing.Top = 210;
            _cmbFurnishing.Width = 200;
            _cmbFurnishing.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbFurnishing.Items.AddRange(new object[] { "auto", "empty", "minimal", "moderate", "full" });
            _cmbFurnishing.SelectedIndex = 0;

            tabInterior.Controls.AddRange(new Control[]
            {
                label5, _cmbRoomType, label6, _cmbRoomStyle, _lblStyleDesc,
                label7, _cmbLight, label8, _cmbAmbience, label9, _cmbFurnishing,
            });

            // ---------------- Exterior
            Label label10 = new Label { Left = 10, Top = 15, Text = "Camera Angle:", Width = 200 };

            _cmbExtCamera.Left = 10;
            _cmbExtCamera.Top = 35;
            _cmbExtCamera.Width = 200;
            _cmbExtCamera.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbExtCamera.Items.AddRange(new object[]
            {
                "auto", "eye_level", "elevation", "low", "elevated", "aerial", "top_down", "close_up",
            });
            _cmbExtCamera.SelectedIndex = 1;

            Label label11 = new Label { Left = 230, Top = 15, Text = "Site Context:", Width = 200 };

            _cmbExtSite.Left = 230;
            _cmbExtSite.Top = 35;
            _cmbExtSite.Width = 200;
            _cmbExtSite.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbExtSite.Items.AddRange(new object[] { "auto", "urban", "suburban", "nature" });
            _cmbExtSite.SelectedIndex = 0;

            Label label12 = new Label { Left = 10, Top = 80, Text = "Time of Day:", Width = 200 };

            _cmbExtTime.Left = 10;
            _cmbExtTime.Top = 100;
            _cmbExtTime.Width = 200;
            _cmbExtTime.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbExtTime.Items.AddRange(new object[]
            {
                "auto", "day", "morning", "golden_hour", "sunset", "dusk", "blue_hour", "night",
            });
            _cmbExtTime.SelectedIndex = 0;

            Label label13 = new Label { Left = 230, Top = 80, Text = "Weather:", Width = 200 };

            _cmbExtWeather.Left = 230;
            _cmbExtWeather.Top = 100;
            _cmbExtWeather.Width = 200;
            _cmbExtWeather.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbExtWeather.Items.AddRange(new object[]
            {
                "clear", "overcast", "cloudy", "hazy", "rain", "fog", "snow",
            });
            _cmbExtWeather.SelectedIndex = 0;

            tabExterior.Controls.AddRange(new Control[]
            {
                label10, _cmbExtCamera, label11, _cmbExtSite, label12, _cmbExtTime, label13, _cmbExtWeather,
            });

            // ---------------- Floor Plan
            Label label14 = new Label { Left = 10, Top = 15, Text = "Plan Mode:", Width = 200 };

            _cmbPlanMode.Left = 10;
            _cmbPlanMode.Top = 35;
            _cmbPlanMode.Width = 200;
            _cmbPlanMode.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPlanMode.Items.AddRange(new object[] { "3d", "2d" });
            _cmbPlanMode.SelectedIndex = 0;

            Label label15 = new Label { Left = 230, Top = 15, Text = "Drawing Style:", Width = 200 };

            _cmbPlanStyle.Left = 230;
            _cmbPlanStyle.Top = 35;
            _cmbPlanStyle.Width = 200;
            _cmbPlanStyle.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPlanStyle.Items.AddRange(new object[] { "architectural", "technical", "sketch", "diagram" });
            _cmbPlanStyle.SelectedIndex = 0;

            Label label16 = new Label { Left = 10, Top = 80, Text = "Color Mode:", Width = 200 };

            _cmbPlanColor.Left = 10;
            _cmbPlanColor.Top = 100;
            _cmbPlanColor.Width = 200;
            _cmbPlanColor.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPlanColor.Items.AddRange(new object[] { "colored", "monochrome", "grayscale" });
            _cmbPlanColor.SelectedIndex = 0;

            Label label17 = new Label { Left = 230, Top = 80, Text = "3D View Type:", Width = 200 };

            _cmbPlanView.Left = 230;
            _cmbPlanView.Top = 100;
            _cmbPlanView.Width = 200;
            _cmbPlanView.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPlanView.Items.AddRange(new object[] { "isometric", "bird_eye", "top_down", "section" });
            _cmbPlanView.SelectedIndex = 0;

            Label label18 = new Label { Left = 10, Top = 145, Text = "Wall Style:", Width = 200 };

            _cmbPlanWall.Left = 10;
            _cmbPlanWall.Top = 165;
            _cmbPlanWall.Width = 200;
            _cmbPlanWall.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPlanWall.Items.AddRange(new object[] { "filled", "outlined", "poche" });
            _cmbPlanWall.SelectedIndex = 0;

            tabPlan.Controls.AddRange(new Control[]
            {
                label14, _cmbPlanMode, label15, _cmbPlanStyle, label16, _cmbPlanColor,
                label17, _cmbPlanView, label18, _cmbPlanWall,
            });

            _tabs.TabPages.Add(tabInterior);
            _tabs.TabPages.Add(tabExterior);
            _tabs.TabPages.Add(tabPlan);

            _buttonOk.Text = "Render INTERIOR";
            _buttonOk.Left = 15;
            _buttonOk.Top = 435;
            _buttonOk.Width = 450;
            _buttonOk.Height = 50;
            _buttonOk.FlatStyle = FlatStyle.Flat;
            _buttonOk.BackColor = Color.FromArgb(28, 151, 234);
            _buttonOk.ForeColor = Color.White;
            _buttonOk.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            _buttonOk.Cursor = Cursors.Hand;
            _buttonOk.FlatAppearance.BorderSize = 0;
            _buttonOk.Click += RenderClick;

            _tabs.SelectedIndexChanged += (sender, e) =>
            {
                if (_tabs.SelectedIndex == 0)
                {
                    _buttonOk.Text = "Render INTERIOR";
                    _buttonOk.BackColor = Color.FromArgb(28, 151, 234);
                }
                else if (_tabs.SelectedIndex == 1)
                {
                    _buttonOk.Text = "Render EXTERIOR / FACADE";
                    _buttonOk.BackColor = Color.FromArgb(46, 204, 113);
                }
                else if (_tabs.SelectedIndex == 2)
                {
                    _buttonOk.Text = "Render FLOOR PLAN";
                    _buttonOk.BackColor = Color.FromArgb(155, 89, 182);
                }
            };

            Controls.AddRange(new Control[]
            {
                label, _prompt, label2, _cmbEngine, label3, _cmbStyle, label4, _cmbGeometry,
                _tabs, _buttonOk,
            });

            AcceptButton = _buttonOk;
        }

        // ------------------------------------------------------------------ render

        private async void RenderClick(object? sender, EventArgs e)
        {
            if (_busy)
            {
                return;
            }

            if (_doc is null || _activeView is null)
            {
                MessageBox.Show(this, "No active view.", "AI Render",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _busy = true;
            string oldTitle = Text;
            _buttonOk.Enabled = false;
            _buttonOk.Text = "Rendering...";
            Text = "AI Render — Rendering...";
            UseWaitCursor = true;

            _cancel?.Dispose();
            _cancel = new CancellationTokenSource();
            CancellationToken token = _cancel.Token;

            try
            {
                string userPrompt = await AiRenderClient.TranslateToEnglishAsync(_prompt.Text, token);
                string prompt = BuildPrompt(userPrompt);

                byte[]? viewPng = null;
                string? exported = ExportCurrentView();
                if (exported is not null)
                {
                    try
                    {
                        viewPng = File.ReadAllBytes(exported);
                    }
                    catch (IOException)
                    {
                        viewPng = null;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        viewPng = null;
                    }

                    try
                    {
                        File.Delete(exported);
                    }
                    catch (IOException)
                    {
                        // Temp fayl qolsa ham mayli.
                    }
                }

                AiRenderResult result = await AiRenderClient.RenderAsync(prompt, viewPng, token);
                if (!result.Ok)
                {
                    MessageBox.Show(this, "AI Render failed:\n\n" + (result.Error ?? "Unknown error."),
                        "AI Render", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string info;
                bool inserted = InsertRender(result.Bytes!, out info);
                DialogResult = DialogResult.OK;
                if (!inserted)
                {
                    MessageBox.Show(this, info, "AI Render", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                Close();
            }
            catch (OperationCanceledException)
            {
                // Foydalanuvchi oynani yopdi.
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "AI Render failed:\n\n" + ex.Message, "AI Render",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                _busy = false;
                if (!IsDisposed && !Disposing)
                {
                    _buttonOk.Enabled = true;
                    _buttonOk.Text = CurrentButtonText();
                    Text = oldTitle;
                    UseWaitCursor = false;
                }
            }
        }

        private string CurrentButtonText()
        {
            if (_tabs.SelectedIndex == 1)
            {
                return "Render EXTERIOR / FACADE";
            }

            if (_tabs.SelectedIndex == 2)
            {
                return "Render FLOOR PLAN";
            }

            return "Render INTERIOR";
        }

        private string BuildPrompt(string userPrompt)
        {
            StringBuilder sb = new StringBuilder();
            int tab = _tabs.SelectedIndex;

            if (tab == 0)
            {
                sb.Append("Photorealistic architectural interior render. ");
                AddOption(sb, "Room type", _cmbRoomType);
                string roomStyle = Selected(_cmbRoomStyle, "Auto");
                if (!string.Equals(roomStyle, "Auto", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append("Interior style: ").Append(roomStyle.ToLowerInvariant()).Append(". ");
                }

                AddOption(sb, "Lighting", _cmbLight);
                AddOption(sb, "Ambience", _cmbAmbience);
                AddOption(sb, "Furnishing level", _cmbFurnishing);
            }
            else if (tab == 1)
            {
                sb.Append("Photorealistic architectural exterior render of the building. ");
                AddOption(sb, "Camera angle", _cmbExtCamera);
                AddOption(sb, "Site context", _cmbExtSite);
                AddOption(sb, "Time of day", _cmbExtTime);
                AddOption(sb, "Weather", _cmbExtWeather);
            }
            else
            {
                sb.Append("Professional architectural floor plan render. ");
                AddOption(sb, "Plan mode", _cmbPlanMode);
                AddOption(sb, "Drawing style", _cmbPlanStyle);
                AddOption(sb, "Color mode", _cmbPlanColor);
                AddOption(sb, "3D view type", _cmbPlanView);
                AddOption(sb, "Wall style", _cmbPlanWall);
            }

            sb.Append("Render style: ").Append(Selected(_cmbStyle, "photoreal")).Append(". ");
            sb.Append("Geometry: ").Append(Selected(_cmbGeometry, "precise")).Append(". ");
            if (string.Equals(Selected(_cmbEngine, "Fast"), "Ultra", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append("Ultra quality: maximum detail, realistic materials and lighting. ");
            }

            string text = (userPrompt ?? string.Empty).Trim();
            if (text.Length > 0)
            {
                sb.Append(text).Append(", highly detailed, 8k, masterpiece");
            }
            else if (tab == 2)
            {
                sb.Append("professional architectural floor plan, clean lines, highly detailed");
            }
            else
            {
                sb.Append("photorealistic architectural photography, highly detailed, 8k resolution, masterpiece");
            }

            return sb.ToString();
        }

        private static string Selected(ComboBox box, string fallback)
        {
            string? value = box.SelectedItem?.ToString();
            return string.IsNullOrWhiteSpace(value) ? fallback : value!;
        }

        private static void AddOption(StringBuilder sb, string label, ComboBox box)
        {
            string value = Selected(box, "auto").Trim();
            if (value.Length == 0 || string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            sb.Append(label).Append(": ").Append(value.ToLowerInvariant()).Append(". ");
        }

        // ------------------------------------------------------------------ eksport va joylash

        /// <summary>Faol ko'rinishni PNG rasmga chiqaradi va fayl yo'lini qaytaradi.</summary>
        private string? ExportCurrentView()
        {
            try
            {
                if (_activeView is null || _activeView.IsTemplate)
                {
                    return null;
                }

                string folder = Path.Combine(Path.GetTempPath(), "BIM", "ai-render");
                Directory.CreateDirectory(folder);

                string path = Path.Combine(folder, "view-" + Guid.NewGuid().ToString("N") + ".png");

                ImageExportOptions options = new ImageExportOptions
                {
                    ZoomType = ZoomFitType.FitToPage,
                    PixelSize = 1920,
                    FilePath = path,
                    FitDirection = FitDirectionType.Horizontal,
                    ExportRange = ExportRange.SetOfViews,
                    HLRandWFViewsFileType = ImageFileType.PNG,
                    ImageResolution = ImageResolution.DPI_150,
                    ShadowViewsFileType = ImageFileType.PNG,
                };

                options.SetViewsAndSheets(new List<ElementId> { _activeView.Id });
                _doc.ExportImage(options);

                string? directory = Path.GetDirectoryName(path);
                string baseName = Path.GetFileNameWithoutExtension(path);

                if (directory is not null && Directory.Exists(directory))
                {
                    string[] files = Directory.GetFiles(directory, baseName + "*.png");
                    if (files.Length > 0)
                    {
                        return files[0];
                    }
                }

                return File.Exists(path) ? path : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Render rasmni yangi Drafting View ga qo'yadi. Bo'lmasa Documents ga saqlaydi.</summary>
        private bool InsertRender(byte[] bytes, out string info)
        {
            info = string.Empty;

            string folder = Path.Combine(Path.GetTempPath(), "BIM", "ai-render");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "render-" + Guid.NewGuid().ToString("N") + ".png");
            File.WriteAllBytes(path, bytes);

            try
            {
                ViewFamilyType? familyType = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewFamilyType))
                    .Cast<ViewFamilyType>()
                    .FirstOrDefault(type => type.ViewFamily == ViewFamily.Drafting);

                if (familyType is null)
                {
                    throw new InvalidOperationException("Drafting view family type not found.");
                }

                string viewName = NextViewName();

                ViewDrafting drafting;
                using (Transaction inject = new Transaction(_doc, "AI Render"))
                {
                    inject.Start();

                    drafting = ViewDrafting.Create(_doc, familyType.Id);
                    drafting.Name = viewName;

                    ImageTypeOptions imageOptions = new ImageTypeOptions(path, false, ImageTypeSource.Import);
                    ImageType imageType = ImageType.Create(_doc, imageOptions);
                    ImagePlacementOptions placement = new ImagePlacementOptions
                    {
                        PlacementPoint = BoxPlacement.Center,
                    };
                    ImageInstance.Create(_doc, drafting, imageType.Id, placement);

                    inject.Commit();
                }

                try
                {
                    _ui.ActiveView = drafting;
                }
                catch (Exception)
                {
                    // Ko'rinish yaratildi, faqat aktiv qilinmadi.
                }

                ResultViewName = viewName;
                return true;
            }
            catch (Exception ex)
            {
                string docs = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BIM AI Render");
                Directory.CreateDirectory(docs);

                string safe = SanitizeName(_activeView?.Name ?? "view");
                string outPath = Path.Combine(docs,
                    "AI Render - " + safe + " (" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ").png");
                File.WriteAllBytes(outPath, bytes);

                info = "The image could not be placed into a drafting view:\n" + ex.Message +
                       "\n\nThe render was saved to:\n" + outPath;
                ResultViewName = outPath;
                return false;
            }
        }

        private string NextViewName()
        {
            string baseName = "AI Render - " + SanitizeName(_activeView.Name.Trim());
            string stamp = DateTime.Now.ToString("HH-mm-ss");
            string name = baseName + " (" + stamp + ")";

            HashSet<string> names = new HashSet<string>();
            foreach (View view in new FilteredElementCollector(_doc).OfClass(typeof(View)).Cast<View>())
            {
                names.Add(view.Name);
            }

            int num = 1;
            while (names.Contains(name))
            {
                name = baseName + " (" + stamp + ") v" + num;
                num++;
            }

            return name;
        }

        private static string SanitizeName(string name)
        {
            string result = name ?? string.Empty;
            foreach (char c in new[]
            {
                '\\', ':', '{', '}', '[', ']', '|', ';', '<', '>', '?', '\'', '~',
            })
            {
                result = result.Replace(c.ToString(), string.Empty);
            }

            return result.Trim();
        }

        private void CancelRender()
        {
            try
            {
                _cancel?.Cancel();
                _cancel?.Dispose();
            }
            catch (ObjectDisposedException)
            {
                // Allaqachon yopilgan.
            }

            _cancel = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CancelRender();
            }

            base.Dispose(disposing);
        }
    }
}
