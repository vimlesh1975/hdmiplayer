using System.Diagnostics;

namespace HdmiPlayer;

public sealed class Form1 : Form
{
    private const string MediaRoot = @"C:\casparcg\_media";

    private readonly TreeView mediaTree = new();
    private readonly TextBox selectedPathText = new();
    private readonly ComboBox displayCombo = new();
    private readonly Button refreshButton = new();
    private readonly Button playButton = new();
    private readonly Button stopButton = new();
    private readonly CheckBox loopCheckBox = new();
    private readonly TrackBar volumeTrackBar = new();
    private readonly Label volumeValueLabel = new();
    private readonly Label statusLabel = new();
    private readonly Label messageLabel = new();
    private readonly System.Windows.Forms.Timer volumeRetryTimer = new();

    private string? selectedMediaPath;
    private Process? outputProcess;

    public Form1()
    {
        BuildInterface();
        WireEvents();
        LoadDisplays();
        LoadMediaTree();
        UpdateOutputState(false);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        volumeRetryTimer.Stop();
        volumeRetryTimer.Dispose();
        StopOutput();
        base.OnFormClosing(e);
    }

    private void BuildInterface()
    {
        Text = "HDMI Screen Player";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(820, 600);
        Size = new Size(1040, 740);
        BackColor = Color.FromArgb(246, 246, 242);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 4,
            BackColor = BackColor
        };
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 14)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var titleBlock = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false,
            Margin = Padding.Empty
        };
        titleBlock.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "HDMI Screen Player",
            ForeColor = Color.FromArgb(24, 107, 103),
            Font = new Font(Font, FontStyle.Bold),
            Margin = Padding.Empty
        });
        titleBlock.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Select media from CasparCG and play it on another screen",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold, GraphicsUnit.Point),
            Margin = new Padding(0, 4, 0, 0)
        });

        statusLabel.AutoSize = true;
        statusLabel.Padding = new Padding(12, 7, 12, 7);
        statusLabel.BorderStyle = BorderStyle.FixedSingle;
        statusLabel.Margin = new Padding(12, 8, 0, 0);

        header.Controls.Add(titleBlock, 0, 0);
        header.Controls.Add(statusLabel, 1, 0);

        var selectedPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        };
        selectedPanel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Selected file",
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(98, 102, 109),
            Margin = new Padding(0, 0, 0, 5)
        });
        selectedPathText.Dock = DockStyle.Top;
        selectedPathText.ReadOnly = true;
        selectedPathText.PlaceholderText = "Select a file from the tree";
        selectedPanel.Controls.Add(selectedPathText);

        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        var mediaGroup = new GroupBox
        {
            Text = @"CasparCG media - C:\casparcg\_media",
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };

        var mediaPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        mediaPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mediaPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        refreshButton.Text = "Refresh";
        refreshButton.AutoSize = true;
        refreshButton.Margin = new Padding(0, 0, 0, 8);
        mediaPanel.Controls.Add(refreshButton, 0, 0);

        mediaTree.Dock = DockStyle.Fill;
        mediaTree.HideSelection = false;
        mediaTree.FullRowSelect = true;
        mediaTree.PathSeparator = @"\";
        mediaPanel.Controls.Add(mediaTree, 0, 1);
        mediaGroup.Controls.Add(mediaPanel);

        var controlsGroup = new GroupBox
        {
            Text = "Output",
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(14, 0, 0, 0)
        };

        var controls = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1
        };

        controls.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Target screen",
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(98, 102, 109),
            Margin = new Padding(0, 0, 0, 5)
        });

        displayCombo.Dock = DockStyle.Top;
        displayCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        displayCombo.Margin = new Padding(0, 0, 0, 14);
        controls.Controls.Add(displayCombo);

        loopCheckBox.Text = "Loop";
        loopCheckBox.Checked = true;
        loopCheckBox.AutoSize = true;
        loopCheckBox.Margin = new Padding(0, 0, 0, 12);
        controls.Controls.Add(loopCheckBox);

        controls.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Volume",
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(98, 102, 109),
            Margin = new Padding(0, 0, 0, 5)
        });

        var volumePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 16)
        };
        volumePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        volumePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        volumeTrackBar.Minimum = 0;
        volumeTrackBar.Maximum = 100;
        volumeTrackBar.Value = 100;
        volumeTrackBar.TickFrequency = 10;
        volumeTrackBar.Dock = DockStyle.Fill;
        volumeValueLabel.AutoSize = true;
        volumeValueLabel.Text = "100%";
        volumeValueLabel.Margin = new Padding(8, 8, 0, 0);
        volumePanel.Controls.Add(volumeTrackBar, 0, 0);
        volumePanel.Controls.Add(volumeValueLabel, 1, 0);
        controls.Controls.Add(volumePanel);

        playButton.Text = "Play selected";
        playButton.Height = 42;
        playButton.Dock = DockStyle.Top;
        playButton.BackColor = Color.FromArgb(24, 107, 103);
        playButton.ForeColor = Color.White;
        playButton.FlatStyle = FlatStyle.Flat;
        playButton.Margin = new Padding(0, 0, 0, 8);
        controls.Controls.Add(playButton);

        stopButton.Text = "Stop output";
        stopButton.Height = 42;
        stopButton.Dock = DockStyle.Top;
        controls.Controls.Add(stopButton);

        controlsGroup.Controls.Add(controls);

        main.Controls.Add(mediaGroup, 0, 0);
        main.Controls.Add(controlsGroup, 1, 0);

        messageLabel.AutoSize = false;
        messageLabel.Dock = DockStyle.Fill;
        messageLabel.Height = 28;
        messageLabel.ForeColor = Color.FromArgb(139, 77, 18);
        messageLabel.Margin = new Padding(0, 12, 0, 0);

        page.Controls.Add(header, 0, 0);
        page.Controls.Add(selectedPanel, 0, 1);
        page.Controls.Add(main, 0, 2);
        page.Controls.Add(messageLabel, 0, 3);

        Controls.Add(page);
    }

    private void WireEvents()
    {
        refreshButton.Click += (_, _) => LoadMediaTree();
        playButton.Click += (_, _) => PlaySelected();
        stopButton.Click += (_, _) => StopOutput();
        volumeTrackBar.ValueChanged += (_, _) =>
        {
            volumeValueLabel.Text = $"{volumeTrackBar.Value}%";
            ApplyCurrentVolumeToOutput();
        };
        volumeRetryTimer.Interval = 250;
        volumeRetryTimer.Tick += (_, _) => ApplyCurrentVolumeToOutput();
        mediaTree.BeforeExpand += (_, e) => LoadChildNodes(e.Node);
        mediaTree.AfterSelect += (_, e) => SelectTreeNode(e.Node);
        mediaTree.NodeMouseDoubleClick += (_, e) =>
        {
            SelectTreeNode(e.Node);
            if (selectedMediaPath is not null)
            {
                PlaySelected();
            }
        };
    }

    private void LoadDisplays()
    {
        displayCombo.Items.Clear();

        foreach (var screen in Screen.AllScreens)
        {
            displayCombo.Items.Add(new DisplayItem(screen));
        }

        var preferred = displayCombo.Items
            .OfType<DisplayItem>()
            .FirstOrDefault(item => !item.Screen.Primary)
            ?? displayCombo.Items.OfType<DisplayItem>().FirstOrDefault();

        if (preferred is not null)
        {
            displayCombo.SelectedItem = preferred;
        }
    }

    private void LoadMediaTree()
    {
        selectedMediaPath = null;
        selectedPathText.Clear();
        mediaTree.Nodes.Clear();

        if (!Directory.Exists(MediaRoot))
        {
            SetMessage(@"C:\casparcg\_media was not found.");
            return;
        }

        var root = new TreeNode(MediaRoot)
        {
            Tag = new MediaNode(MediaRoot, true)
        };
        mediaTree.Nodes.Add(root);
        LoadChildNodes(root);
        root.Expand();
        SetMessage(string.Empty);
    }

    private void LoadChildNodes(TreeNode? node)
    {
        if (node?.Tag is not MediaNode { IsDirectory: true } mediaNode || mediaNode.Loaded)
        {
            return;
        }

        node.Nodes.Clear();

        try
        {
            var directory = new DirectoryInfo(mediaNode.FullPath);
            foreach (var childDirectory in directory.EnumerateDirectories().OrderBy(item => item.Name))
            {
                var child = new TreeNode(childDirectory.Name)
                {
                    Tag = new MediaNode(childDirectory.FullName, true)
                };
                child.Nodes.Add(new TreeNode("Loading..."));
                node.Nodes.Add(child);
            }

            foreach (var file in directory.EnumerateFiles().OrderBy(item => item.Name))
            {
                node.Nodes.Add(new TreeNode($"{file.Name} ({FormatFileSize(file.Length)})")
                {
                    Tag = new MediaNode(file.FullName, false)
                });
            }

            mediaNode.Loaded = true;
        }
        catch (Exception ex)
        {
            node.Nodes.Add(new TreeNode($"Could not load folder: {ex.Message}"));
        }
    }

    private void SelectTreeNode(TreeNode? node)
    {
        if (node?.Tag is not MediaNode mediaNode || mediaNode.IsDirectory)
        {
            selectedMediaPath = null;
            selectedPathText.Clear();
            return;
        }

        selectedMediaPath = mediaNode.FullPath;
        selectedPathText.Text = selectedMediaPath;
        SetMessage(string.Empty);
    }

    private void PlaySelected()
    {
        if (string.IsNullOrWhiteSpace(selectedMediaPath) || !File.Exists(selectedMediaPath))
        {
            SetMessage("Select a file from the media tree first.");
            return;
        }

        var ffplayPath = FindFfplayPath();
        if (ffplayPath is null)
        {
            SetMessage(@"FFplay was not found. Copy ffplay.exe to D:\hdmiplayer\tools\ffplay.exe.");
            return;
        }

        var display = (displayCombo.SelectedItem as DisplayItem)?.Screen ?? Screen.PrimaryScreen;
        if (display is null)
        {
            SetMessage("No display was detected.");
            return;
        }

        StopOutput();

        var bounds = display.Bounds;
        var startInfo = new ProcessStartInfo(ffplayPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(ffplayPath) ?? AppContext.BaseDirectory
        };

        AddArguments(
            startInfo,
            "-hide_banner",
            "-loglevel", "warning",
            "-left", bounds.X.ToString(),
            "-top", bounds.Y.ToString(),
            "-x", bounds.Width.ToString(),
            "-y", bounds.Height.ToString(),
            "-noborder",
            "-alwaysontop",
            "-window_title", "HDMI Screen Player Output",
            "-vf", CreateStretchFilter(bounds),
            "-volume", volumeTrackBar.Value.ToString());

        if (loopCheckBox.Checked || IsImageFile(selectedMediaPath))
        {
            AddArguments(startInfo, "-loop", "0");
        }
        else
        {
            AddArguments(startInfo, "-autoexit");
        }

        startInfo.ArgumentList.Add(selectedMediaPath);

        try
        {
            var process = Process.Start(startInfo);
            if (process is null)
            {
                SetMessage("FFplay did not start.");
                return;
            }

            outputProcess = process;
            outputProcess.EnableRaisingEvents = true;
            outputProcess.Exited += (_, _) => InvokeIfNeeded(() =>
            {
                if (ReferenceEquals(outputProcess, process))
                {
                    volumeRetryTimer.Stop();
                    outputProcess.Dispose();
                    outputProcess = null;
                    UpdateOutputState(false);
                    SetMessage("Output closed.");
                }
            });

            UpdateOutputState(true, display);
            volumeRetryTimer.Start();
            ApplyCurrentVolumeToOutput();
            SetMessage(string.Empty);
        }
        catch (Exception ex)
        {
            SetMessage($"Could not start FFplay: {ex.Message}");
            UpdateOutputState(false);
        }
    }

    private void StopOutput()
    {
        volumeRetryTimer.Stop();
        var process = outputProcess;
        outputProcess = null;

        if (process is not null)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // The process may already have exited.
            }
            finally
            {
                process.Dispose();
            }
        }

        UpdateOutputState(false);
    }

    private void ApplyCurrentVolumeToOutput()
    {
        var process = outputProcess;
        if (process is null)
        {
            volumeRetryTimer.Stop();
            return;
        }

        try
        {
            if (process.HasExited)
            {
                volumeRetryTimer.Stop();
                return;
            }

            var volume = volumeTrackBar.Value / 100f;
            if (AudioSessionVolume.TrySetProcessVolume(process.Id, volume))
            {
                volumeRetryTimer.Stop();
            }
            else if (!volumeRetryTimer.Enabled)
            {
                volumeRetryTimer.Start();
            }
        }
        catch
        {
            if (!volumeRetryTimer.Enabled)
            {
                volumeRetryTimer.Start();
            }
        }
    }

    private void UpdateOutputState(bool isOpen, Screen? display = null)
    {
        statusLabel.Text = isOpen
            ? $"Output open: {display?.Bounds.Width}x{display?.Bounds.Height}"
            : "Output closed";
        statusLabel.BackColor = isOpen ? Color.FromArgb(232, 244, 240) : Color.White;
        statusLabel.ForeColor = isOpen ? Color.FromArgb(15, 85, 81) : Color.FromArgb(98, 102, 109);
    }

    private void SetMessage(string text)
    {
        messageLabel.Text = text;
    }

    private static void AddArguments(ProcessStartInfo startInfo, params string[] arguments)
    {
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }
    }

    private static string? FindFfplayPath()
    {
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "ffplay.exe"),
            Path.Combine(AppContext.BaseDirectory, "tools", "ffplay.exe"),
            Path.Combine(Environment.CurrentDirectory, "tools", "ffplay.exe")
        };

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            candidates.Add(Path.Combine(directory.FullName, "tools", "ffplay.exe"));
            directory = directory.Parent;
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    private static bool IsImageFile(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension is ".bmp" or ".gif" or ".jpeg" or ".jpg" or ".png" or ".tga" or ".tif" or ".tiff" or ".webp";
    }

    private static string CreateStretchFilter(Rectangle bounds)
    {
        var width = Math.Max(1, bounds.Width);
        var height = Math.Max(1, bounds.Height);
        return $"scale={width}:{height}:force_original_aspect_ratio=disable,setsar=1,setdar={width}/{height}";
    }

    private static string FormatFileSize(long size)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = (double)size;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.#} {units[unit]}";
    }

    private void InvokeIfNeeded(Action action)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    private sealed class MediaNode(string fullPath, bool isDirectory)
    {
        public string FullPath { get; } = fullPath;
        public bool IsDirectory { get; } = isDirectory;
        public bool Loaded { get; set; }
    }

    private sealed class DisplayItem(Screen screen)
    {
        public Screen Screen { get; } = screen;

        public override string ToString()
        {
            var bounds = Screen.Bounds;
            var type = Screen.Primary ? "primary" : "secondary";
            return $"{bounds.Width}x{bounds.Height} at {bounds.X}, {bounds.Y} ({type})";
        }
    }
}
