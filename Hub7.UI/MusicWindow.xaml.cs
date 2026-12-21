using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using Hub7.Core.Services;
using Microsoft.Win32;

namespace Hub7.UI
{
    public partial class MusicWindow : Window
    {
        private readonly MediaPlayer player = new MediaPlayer();
        private readonly List<string> tracks = new List<string>();
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Random random = new Random();
        private readonly MusicLibraryService libraryService = new MusicLibraryService();
        private bool isPlaying;
        private bool shuffle;
        private int repeatMode;

        public MusicWindow()
        {
            InitializeComponent();
            Loaded += MusicWindowLoaded;
            player.Volume = 0.70;
            player.MediaEnded += PlayerMediaEnded;
            timer.Interval = TimeSpan.FromMilliseconds(250);
            timer.Tick += TimerTick;
            timer.Start();
            RefreshTracks();
        }

        public bool IsPlaying
        {
            get { return isPlaying; }
        }

        public string CurrentTrackTitle
        {
            get
            {
                if (TracksList != null && TracksList.SelectedIndex >= 0 &&
                    TracksList.SelectedIndex < tracks.Count)
                {
                    return Path.GetFileNameWithoutExtension(tracks[TracksList.SelectedIndex]);
                }
                return "Нет воспроизведения";
            }
        }

        public double PositionSeconds
        {
            get { return player.Position.TotalSeconds; }
        }

        public double DurationSeconds
        {
            get
            {
                return player.NaturalDuration.HasTimeSpan
                    ? player.NaturalDuration.TimeSpan.TotalSeconds
                    : 0;
            }
        }

        private void MusicWindowLoaded(object sender, RoutedEventArgs e)
        {
            BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(150))));
        }

        private void AddFilesClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "Аудио|*.mp3;*.wav;*.m4a"
            };
            if (dialog.ShowDialog() == true)
            {
                Import(dialog.FileNames);
            }
        }

        private void Import(IEnumerable<string> files)
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "music");
            Directory.CreateDirectory(directory);
            foreach (string file in files.Where(IsSupported))
            {
                string destination = Path.Combine(directory, Path.GetFileName(file));
                if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(destination),
                    StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(file, destination, true);
                }
                if (!tracks.Any(track =>
                    string.Equals(track, destination, StringComparison.OrdinalIgnoreCase)))
                {
                    tracks.Add(destination);
                }
            }
            RefreshTracks();
        }

        private static bool IsSupported(string file)
        {
            string extension = Path.GetExtension(file);
            return extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".wav", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".m4a", StringComparison.OrdinalIgnoreCase);
        }

        private void RefreshTracks()
        {
            TracksList.ItemsSource = null;
            TracksList.ItemsSource = tracks.Select(Path.GetFileNameWithoutExtension).ToArray();
            EmptyLibraryText.Visibility = tracks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            StatusText.Text = "Треков: " + tracks.Count + " · Сейчас играет: " +
                              (TracksList.SelectedIndex >= 0 && TracksList.SelectedIndex < tracks.Count
                                  ? Path.GetFileNameWithoutExtension(tracks[TracksList.SelectedIndex])
                                  : "нет");
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void MusicSearchChanged(object sender, TextChangedEventArgs e)
        {
            string query = MusicSearchBox.Text ?? string.Empty;
            TracksList.ItemsSource = tracks
                .Select(track => new
                {
                    Path = track,
                    Name = Path.GetFileNameWithoutExtension(track)
                })
                .Where(track => string.IsNullOrEmpty(query) ||
                                track.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(track => track.Name)
                .ToArray();
        }

        private void RemoveClick(object sender, RoutedEventArgs e)
        {
            int index = TracksList.SelectedIndex;
            if (index < 0 || index >= tracks.Count)
            {
                return;
            }
            player.Stop();
            tracks.RemoveAt(index);
            RefreshTracks();
        }

        private void OpenFolderClick(object sender, RoutedEventArgs e)
        {
            Process.Start("explorer.exe", "\"" + libraryService.MusicDirectory + "\"");
        }

        private void TrackSelected(object sender, SelectionChangedEventArgs e)
        {
            if (TracksList.SelectedIndex >= 0)
            {
                PlayTrack(TracksList.SelectedIndex);
            }
        }

        private void PlayTrack(int index)
        {
            if (index < 0 || index >= tracks.Count)
            {
                return;
            }
            TracksList.SelectedIndex = index;
            TrackTitle.Text = Path.GetFileNameWithoutExtension(tracks[index]);
            player.Open(new Uri(tracks[index]));
            player.Play();
            isPlaying = true;
            PlayButton.Content = "Ⅱ";
        }

        private void PlayPauseClick(object sender, RoutedEventArgs e)
        {
            if (tracks.Count == 0)
            {
                return;
            }
            if (!isPlaying)
            {
                player.Play();
                isPlaying = true;
                PlayButton.Content = "Ⅱ";
            }
            else
            {
                player.Pause();
                isPlaying = false;
                PlayButton.Content = "▶";
            }
        }

        private void PrevClick(object sender, RoutedEventArgs e)
        {
            if (tracks.Count == 0)
            {
                return;
            }
            int index = TracksList.SelectedIndex <= 0 ? tracks.Count - 1 : TracksList.SelectedIndex - 1;
            PlayTrack(index);
        }

        private void NextClick(object sender, RoutedEventArgs e)
        {
            PlayNext();
        }

        private void PlayNext()
        {
            if (tracks.Count == 0)
            {
                return;
            }
            int index;
            if (shuffle)
            {
                index = tracks.Count == 1 ? 0 : random.Next(tracks.Count);
            }
            else
            {
                index = TracksList.SelectedIndex + 1;
                if (index >= tracks.Count)
                {
                    index = 0;
                }
            }
            PlayTrack(index);
        }

        private void PlayerMediaEnded(object sender, EventArgs e)
        {
            if (repeatMode == 1)
            {
                PlayTrack(TracksList.SelectedIndex);
            }
            else if (repeatMode == 2 || TracksList.SelectedIndex < tracks.Count - 1)
            {
                PlayNext();
            }
        }

        private void TimerTick(object sender, EventArgs e)
        {
            if (!player.NaturalDuration.HasTimeSpan)
            {
                return;
            }
            TimeSpan position = player.Position;
            TimeSpan duration = player.NaturalDuration.TimeSpan;
            PositionSlider.Maximum = duration.TotalSeconds;
            PositionSlider.Value = position.TotalSeconds;
            ProgressText.Text = Format(position) + " / " + Format(duration);
        }

        private void SeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            player.Position = TimeSpan.FromSeconds(PositionSlider.Value);
        }

        private void VolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            player.Volume = VolumeSlider.Value / 100.0;
        }

        private void ShuffleClick(object sender, RoutedEventArgs e)
        {
            shuffle = !shuffle;
            ShuffleButton.Opacity = shuffle ? 1 : 0.55;
        }

        private void RepeatClick(object sender, RoutedEventArgs e)
        {
            repeatMode = (repeatMode + 1) % 3;
            RepeatButton.Content = repeatMode == 0 ? "Повтор: Нет" :
                repeatMode == 1 ? "Повтор: Один" : "Повтор: Все";
        }

        private void ClearClick(object sender, RoutedEventArgs e)
        {
            player.Stop();
            tracks.Clear();
            RefreshTracks();
            TrackTitle.Text = "Библиотека пуста";
        }

        private void MusicDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            DragHint.Visibility = e.Effects == DragDropEffects.Copy
                ? Visibility.Visible
                : Visibility.Collapsed;
            e.Handled = true;
        }

        private void MusicDrop(object sender, DragEventArgs e)
        {
            DragHint.Visibility = Visibility.Collapsed;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null)
            {
                Import(files);
            }
        }

        private static string Format(TimeSpan value)
        {
            return value.TotalHours >= 1
                ? value.ToString(@"h\:mm\:ss")
                : value.ToString(@"mm\:ss");
        }
    }
}
