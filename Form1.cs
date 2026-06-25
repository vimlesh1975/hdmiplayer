using System.Diagnostics;
using System.Text.Json;

namespace HdmiPlayer;

public sealed class Form1 : Form
{
    private const string DefaultMediaRoot = @"C:\casparcg\_media";
    private const int MaxSearchResults = 500;
    private const int PlaylistImageSeconds = 5;

    private readonly GroupBox mediaGroup = new();
    private readonly TreeView mediaTree = new();
    private readonly TextBox selectedPathText = new();
    private readonly ComboBox displayCombo = new();
    private readonly Button selectFolderButton = new();
    private readonly Button refreshButton = new();
    private readonly TextBox searchTextBox = new();
    private readonly Button playButton = new();
    private readonly Button stopButton = new();
    private readonly ListBox playlistListBox = new();
    private readonly Button addToPlaylistButton = new();
    private readonly Button removeFromPlaylistButton = new();
    private readonly Button clearPlaylistButton = new();
    private readonly Button playPlaylistButton = new();
    private readonly CheckBox loopCheckBox = new();
    private readonly TrackBar volumeTrackBar = new();
    private readonly Label volumeValueLabel = new();
    private readonly Label statusLabel = new();
    private readonly Label messageLabel = new();
    private readonly System.Windows.Forms.Timer volumeRetryTimer = new();

    private string mediaRoot = DefaultMediaRoot;
    private string? selectedDisplayDeviceName;
    private bool loopEnabled = true;
    private string? selectedMediaPath;
    private Process? outputProcess;
    private int searchResultCount;
    private bool playlistMode;
    private int playlistIndex = -1;

    public Form1()
    {
        LoadSettings();
        BuildInterface();
        LoadDisplays();
        LoadMediaTree();
        WireEvents();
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
        MinimumSize = new Size(600, 420);
        Size = new Size(720, 500);
        BackColor = Color.FromArgb(246, 246, 242);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            ColumnCount = 1,
            RowCount = 5,
            BackColor = BackColor
        };
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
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
            Font = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
            Margin = Padding.Empty
        });

        statusLabel.AutoSize = true;
        statusLabel.Padding = new Padding(8, 4, 8, 4);
        statusLabel.BorderStyle = BorderStyle.FixedSingle;
        statusLabel.Margin = new Padding(8, 0, 0, 0);

        header.Controls.Add(titleBlock, 0, 0);
        header.Controls.Add(statusLabel, 1, 0);

        var playlistGroup = new GroupBox
        {
            Text = "Playlist",
            Dock = DockStyle.Top,
            Height = 88,
            Padding = new Padding(6),
            Margin = new Padding(0, 0, 0, 6)
        };

        var playlistPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        playlistPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        playlistPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        playlistListBox.Dock = DockStyle.Fill;
        playlistListBox.IntegralHeight = false;
        playlistListBox.Margin = new Padding(0, 0, 8, 0);
        playlistPanel.Controls.Add(playlistListBox, 0, 0);

        var playlistActions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        playlistActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        playlistActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        playlistActions.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        playlistActions.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        addToPlaylistButton.Text = "Add to list";
        addToPlaylistButton.Dock = DockStyle.Fill;
        playPlaylistButton.Text = "Play list";
        playPlaylistButton.Dock = DockStyle.Fill;
        removeFromPlaylistButton.Text = "Remove";
        removeFromPlaylistButton.Dock = DockStyle.Fill;
        clearPlaylistButton.Text = "Clear";
        clearPlaylistButton.Dock = DockStyle.Fill;

        playlistActions.Controls.Add(addToPlaylistButton, 0, 0);
        playlistActions.Controls.Add(playPlaylistButton, 1, 0);
        playlistActions.Controls.Add(removeFromPlaylistButton, 0, 1);
        playlistActions.Controls.Add(clearPlaylistButton, 1, 1);
        playlistPanel.Controls.Add(playlistActions, 1, 0);
        playlistGroup.Controls.Add(playlistPanel);

        var selectedPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };
        selectedPanel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Selected file",
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(98, 102, 109),
            Margin = new Padding(0, 0, 0, 2)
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

        UpdateMediaGroupTitle();
        mediaGroup.Dock = DockStyle.Fill;
        mediaGroup.Padding = new Padding(6);

        var mediaPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        mediaPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mediaPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mediaPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var mediaActions = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 4),
            WrapContents = false
        };

        selectFolderButton.Text = "Folder";
        selectFolderButton.AutoSize = true;
        selectFolderButton.Height = 26;
        selectFolderButton.Margin = new Padding(0, 0, 4, 0);
        mediaActions.Controls.Add(selectFolderButton);

        refreshButton.Text = "Refresh";
        refreshButton.AutoSize = true;
        refreshButton.Height = 26;
        refreshButton.Margin = Padding.Empty;
        mediaActions.Controls.Add(refreshButton);

        mediaPanel.Controls.Add(mediaActions, 0, 0);

        searchTextBox.Dock = DockStyle.Top;
        searchTextBox.PlaceholderText = "Search";
        searchTextBox.Margin = new Padding(0, 0, 0, 4);
        mediaPanel.Controls.Add(searchTextBox, 0, 1);

        mediaTree.Dock = DockStyle.Fill;
        mediaTree.HideSelection = false;
        mediaTree.FullRowSelect = true;
        mediaTree.PathSeparator = @"\";
        mediaPanel.Controls.Add(mediaTree, 0, 2);
        mediaGroup.Controls.Add(mediaPanel);

        var controlsGroup = new GroupBox
        {
            Text = "Output",
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            Margin = new Padding(8, 0, 0, 0)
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
            Margin = new Padding(0, 0, 0, 2)
        });

        displayCombo.Dock = DockStyle.Top;
        displayCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        displayCombo.Margin = new Padding(0, 0, 0, 8);
        controls.Controls.Add(displayCombo);

        loopCheckBox.Text = "Loop";
        loopCheckBox.Checked = loopEnabled;
        loopCheckBox.AutoSize = true;
        loopCheckBox.Margin = new Padding(0, 0, 0, 8);
        controls.Controls.Add(loopCheckBox);

        controls.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Volume",
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(98, 102, 109),
            Margin = new Padding(0, 0, 0, 2)
        });

        var volumePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };
        volumePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        volumePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        volumeTrackBar.Minimum = 0;
        volumeTrackBar.Maximum = 100;
        volumeTrackBar.Value = 100;
        volumeTrackBar.TickFrequency = 10;
        volumeTrackBar.Height = 28;
        volumeTrackBar.Dock = DockStyle.Fill;
        volumeValueLabel.AutoSize = true;
        volumeValueLabel.Text = "100%";
        volumeValueLabel.Margin = new Padding(4, 5, 0, 0);
        volumePanel.Controls.Add(volumeTrackBar, 0, 0);
        volumePanel.Controls.Add(volumeValueLabel, 1, 0);
        controls.Controls.Add(volumePanel);

        playButton.Text = "Play selected";
        playButton.Height = 32;
        playButton.Dock = DockStyle.Top;
        playButton.BackColor = Color.FromArgb(24, 107, 103);
        playButton.ForeColor = Color.White;
        playButton.FlatStyle = FlatStyle.Flat;
        playButton.Margin = new Padding(0, 0, 0, 5);
        controls.Controls.Add(playButton);

        stopButton.Text = "Stop output";
        stopButton.Height = 32;
        stopButton.Dock = DockStyle.Top;
        stopButton.Margin = Padding.Empty;
        controls.Controls.Add(stopButton);

        controlsGroup.Controls.Add(controls);

        main.Controls.Add(mediaGroup, 0, 0);
        main.Controls.Add(controlsGroup, 1, 0);

        messageLabel.AutoSize = false;
        messageLabel.Dock = DockStyle.Fill;
        messageLabel.Height = 28;
        messageLabel.ForeColor = Color.FromArgb(139, 77, 18);
        messageLabel.Margin = new Padding(0, 6, 0, 0);

        page.Controls.Add(header, 0, 0);
        page.Controls.Add(playlistGroup, 0, 1);
        page.Controls.Add(selectedPanel, 0, 2);
        page.Controls.Add(main, 0, 3);
        page.Controls.Add(messageLabel, 0, 4);

        Controls.Add(page);
    }

    private void WireEvents()
    {
        selectFolderButton.Click += (_, _) => SelectMediaFolder();
        refreshButton.Click += (_, _) =>
        {
            searchTextBox.Clear();
            LoadMediaTree();
        };
        searchTextBox.TextChanged += (_, _) => ApplySearch();
        addToPlaylistButton.Click += (_, _) => AddSelectedToPlaylist();
        removeFromPlaylistButton.Click += (_, _) => RemoveSelectedPlaylistItem();
        clearPlaylistButton.Click += (_, _) => ClearPlaylist();
        playPlaylistButton.Click += (_, _) => PlayPlaylist();
        displayCombo.SelectedIndexChanged += (_, _) =>
        {
            if (displayCombo.SelectedItem is DisplayItem item)
            {
                selectedDisplayDeviceName = item.Screen.DeviceName;
                SaveSettings();
            }
        };
        loopCheckBox.CheckedChanged += (_, _) =>
        {
            loopEnabled = loopCheckBox.Checked;
            SaveSettings();
        };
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

        var saved = displayCombo.Items
            .OfType<DisplayItem>()
            .FirstOrDefault(item => string.Equals(
                item.Screen.DeviceName,
                selectedDisplayDeviceName,
                StringComparison.OrdinalIgnoreCase));

        var preferred = saved
            ?? displayCombo.Items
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
        UpdateMediaGroupTitle();

        if (!Directory.Exists(mediaRoot))
        {
            SetMessage($"{mediaRoot} was not found.");
            return;
        }

        var root = new TreeNode(mediaRoot)
        {
            Tag = new MediaNode(mediaRoot, true)
        };
        mediaTree.Nodes.Add(root);
        LoadChildNodes(root);
        root.Expand();
        SetMessage(string.Empty);
    }

    private void ApplySearch()
    {
        if (string.IsNullOrWhiteSpace(searchTextBox.Text))
        {
            LoadMediaTree();
            return;
        }

        selectedMediaPath = null;
        selectedPathText.Clear();
        mediaTree.Nodes.Clear();

        if (!Directory.Exists(mediaRoot))
        {
            SetMessage($"{mediaRoot} was not found.");
            return;
        }

        var query = searchTextBox.Text.Trim();
        var root = BuildFilteredNode(new DirectoryInfo(mediaRoot), query);
        if (root is null)
        {
            mediaTree.Nodes.Add(new TreeNode("No matches"));
            SetMessage("No matches.");
            return;
        }

        mediaTree.Nodes.Add(root);
        root.Expand();
        SetMessage(string.Empty);
    }

    private void SelectMediaFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select the folder to show in the media tree",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(mediaRoot) ? mediaRoot : DefaultMediaRoot,
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            return;
        }

        mediaRoot = dialog.SelectedPath;
        SaveSettings();
        searchTextBox.Clear();
        LoadMediaTree();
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

    private TreeNode? BuildFilteredNode(DirectoryInfo directory, string query)
    {
        var root = new TreeNode(directory.FullName)
        {
            Tag = new MediaNode(directory.FullName, true)
        };

        searchResultCount = 0;
        AddFilteredChildren(root, directory, query);

        return root.Nodes.Count > 0 ? root : null;
    }

    private bool AddFilteredChildren(TreeNode parent, DirectoryInfo directory, string query)
    {
        var hasMatch = false;

        try
        {
            foreach (var childDirectory in directory.EnumerateDirectories().OrderBy(item => item.Name))
            {
                if (searchResultCount >= MaxSearchResults)
                {
                    break;
                }

                var directoryMatches = childDirectory.Name.Contains(query, StringComparison.OrdinalIgnoreCase);
                var childNode = new TreeNode(childDirectory.Name)
                {
                    Tag = new MediaNode(childDirectory.FullName, true)
                };

                var childHasMatch = AddFilteredChildren(childNode, childDirectory, query);
                if (directoryMatches || childHasMatch)
                {
                    parent.Nodes.Add(childNode);
                    childNode.Expand();
                    hasMatch = true;
                    searchResultCount++;
                }
            }

            foreach (var file in directory.EnumerateFiles().OrderBy(item => item.Name))
            {
                if (searchResultCount >= MaxSearchResults)
                {
                    break;
                }

                if (!file.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                parent.Nodes.Add(new TreeNode($"{file.Name} ({FormatFileSize(file.Length)})")
                {
                    Tag = new MediaNode(file.FullName, false)
                });
                hasMatch = true;
                searchResultCount++;
            }
        }
        catch
        {
            return hasMatch;
        }

        return hasMatch;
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

        playlistMode = false;
        playlistIndex = -1;
        StopOutput();
        StartFfplay(selectedMediaPath, usePlaylistRules: false);
    }

    private bool StartFfplay(string mediaPath, bool usePlaylistRules)
    {
        var ffplayPath = FindFfplayPath();
        if (ffplayPath is null)
        {
            SetMessage("FFplay was not found. Put ffplay.exe beside HdmiPlayer.exe.");
            return false;
        }

        var display = (displayCombo.SelectedItem as DisplayItem)?.Screen ?? Screen.PrimaryScreen;
        if (display is null)
        {
            SetMessage("No display was detected.");
            return false;
        }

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

        if (usePlaylistRules)
        {
            if (IsImageFile(mediaPath))
            {
                AddArguments(startInfo, "-loop", "1", "-t", PlaylistImageSeconds.ToString(), "-autoexit");
            }
            else
            {
                AddArguments(startInfo, "-autoexit");
            }
        }
        else if (loopCheckBox.Checked || IsImageFile(mediaPath))
        {
            AddArguments(startInfo, "-loop", "0");
        }
        else
        {
            AddArguments(startInfo, "-autoexit");
        }

        startInfo.ArgumentList.Add(mediaPath);

        try
        {
            var process = Process.Start(startInfo);
            if (process is null)
            {
                SetMessage("FFplay did not start.");
                return false;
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

                    if (playlistMode)
                    {
                        PlayNextPlaylistItem();
                    }
                    else
                    {
                        UpdateOutputState(false);
                        SetMessage("Output closed.");
                    }
                }
            });

            UpdateOutputState(true, display);
            volumeRetryTimer.Start();
            ApplyCurrentVolumeToOutput();
            SetMessage(string.Empty);
            return true;
        }
        catch (Exception ex)
        {
            SetMessage($"Could not start FFplay: {ex.Message}");
            UpdateOutputState(false);
            return false;
        }
    }

    private void StopOutput()
    {
        volumeRetryTimer.Stop();
        playlistMode = false;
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

    private void AddSelectedToPlaylist()
    {
        if (string.IsNullOrWhiteSpace(selectedMediaPath) || !File.Exists(selectedMediaPath))
        {
            SetMessage("Select a file from the media tree first.");
            return;
        }

        playlistListBox.Items.Add(new PlaylistItem(selectedMediaPath));
        SetMessage($"Added {Path.GetFileName(selectedMediaPath)}.");
    }

    private void RemoveSelectedPlaylistItem()
    {
        var index = playlistListBox.SelectedIndex;
        if (index < 0)
        {
            return;
        }

        playlistListBox.Items.RemoveAt(index);
        if (playlistIndex >= index)
        {
            playlistIndex--;
        }
    }

    private void ClearPlaylist()
    {
        playlistListBox.Items.Clear();
        playlistIndex = -1;
        playlistMode = false;
    }

    private void PlayPlaylist()
    {
        if (playlistListBox.Items.Count == 0 && !string.IsNullOrWhiteSpace(selectedMediaPath) && File.Exists(selectedMediaPath))
        {
            AddSelectedToPlaylist();
        }

        if (playlistListBox.Items.Count == 0)
        {
            SetMessage("Add files to the playlist first.");
            return;
        }

        StopOutput();
        playlistMode = true;
        playlistIndex = -1;
        PlayNextPlaylistItem();
    }

    private void PlayNextPlaylistItem()
    {
        playlistIndex++;

        if (playlistIndex >= playlistListBox.Items.Count)
        {
            playlistMode = false;
            playlistIndex = -1;
            UpdateOutputState(false);
            SetMessage("Playlist complete.");
            return;
        }

        playlistListBox.SelectedIndex = playlistIndex;

        if (playlistListBox.Items[playlistIndex] is not PlaylistItem item || !File.Exists(item.FullPath))
        {
            PlayNextPlaylistItem();
            return;
        }

        selectedMediaPath = item.FullPath;
        selectedPathText.Text = selectedMediaPath;

        if (!StartFfplay(item.FullPath, usePlaylistRules: true))
        {
            playlistMode = false;
        }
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

    private void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return;
            }

            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
            if (settings is null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(settings.MediaRoot))
            {
                mediaRoot = settings.MediaRoot;
            }

            selectedDisplayDeviceName = settings.TargetDisplayDeviceName;
            loopEnabled = settings.Loop;
        }
        catch
        {
            mediaRoot = DefaultMediaRoot;
            selectedDisplayDeviceName = null;
            loopEnabled = true;
        }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var settings = new AppSettings
            {
                MediaRoot = mediaRoot,
                TargetDisplayDeviceName = selectedDisplayDeviceName,
                Loop = loopEnabled
            };
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Settings are helpful, but playback should not depend on saving them.
        }
    }

    private static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HdmiPlayer");

    private static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    private void UpdateMediaGroupTitle()
    {
        mediaGroup.Text = $"Media - {ShortenPath(mediaRoot, 44)}";
    }

    private static string ShortenPath(string path, int maxLength)
    {
        if (path.Length <= maxLength)
        {
            return path;
        }

        var trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var root = Path.GetPathRoot(trimmed) ?? string.Empty;
        var leaf = Path.GetFileName(trimmed);

        if (string.IsNullOrWhiteSpace(leaf))
        {
            return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
        }

        var shortened = $"{root}...\\{leaf}";
        if (shortened.Length <= maxLength)
        {
            return shortened;
        }

        return leaf.Length + 4 <= maxLength ? $"...\\{leaf}" : $"...\\{leaf[^Math.Min(leaf.Length, maxLength - 4)..]}";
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
            Path.Combine(Environment.CurrentDirectory, "ffplay.exe")
        };

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            candidates.Add(Path.Combine(directory.FullName, "ffplay.exe"));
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

    private sealed class PlaylistItem(string fullPath)
    {
        public string FullPath { get; } = fullPath;

        public override string ToString()
        {
            return Path.GetFileName(FullPath);
        }
    }

    private sealed class AppSettings
    {
        public string? MediaRoot { get; set; }
        public string? TargetDisplayDeviceName { get; set; }
        public bool Loop { get; set; } = true;
    }
}
