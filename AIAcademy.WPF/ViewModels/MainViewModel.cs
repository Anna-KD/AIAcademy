using AIAcademy.Core;
using AIAcademy.Core.Base;
using AIAcademy.Core.Interfaces;
using AIAcademy.Core.Models;
using AIAcademy.Core.Repositories;
using AIAcademy.WPF.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using AIAcademy.Core.Persistence;
using AIAcademy.WPF.Services;

namespace AIAcademy.WPF.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        // ===== Dependencies injected through the constructor =====
        private readonly IWorldStorage _storage;
        private readonly IFileDialogService _dialogs;

        // Name of the storage implementation selected in DI (shown in the log)
        public string StorageName => _storage.GetType().Name;
        // ===== Storage units (one per type) =====
        private IReadOnlyList<IRepositoryEntry> _repositories = Array.Empty<IRepositoryEntry>();
        public IReadOnlyList<IRepositoryEntry> Repositories
        {
            get => _repositories;
            private set => SetProperty(ref _repositories, value);   // notifies the ComboBox
        }

        // ===== List that is visible in ListBox =====
        public ObservableCollection<RobotTeacher> Robots { get; } = new();

        // ===== Vol.3: robots that can be selected for calculation =====
        public ObservableCollection<RobotSelection> RobotSelections { get; } = new();

        private IRepositoryEntry? _selectedRepository;
        public IRepositoryEntry? SelectedRepository
        {
            get => _selectedRepository;
            set
            {
                if (SetProperty(ref _selectedRepository, value))
                    RefreshRobots();
            }
        }

        private RobotTeacher? _selectedRobot;
        public RobotTeacher? SelectedRobot
        {
            get => _selectedRobot;
            set => SetProperty(ref _selectedRobot, value);
        }

        private string _newRobotName = "";
        public string NewRobotName
        {
            get => _newRobotName;
            set => SetProperty(ref _newRobotName, value);
        }
        private string _newGroupName = "";
        public string NewGroupName
        {
            get => _newGroupName;
            set => SetProperty(ref _newGroupName, value);
        }
        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                    RefreshRobots();
            }
        }

        private string _logText = "";
        public string LogText
        {
            get => _logText;
            private set => SetProperty(ref _logText, value);
        }

        private string _summaryText = "";
        public string SummaryText
        {
            get => _summaryText;
            private set => SetProperty(ref _summaryText, value);
        }

        private int _workload = 5000000;
        public int Workload
        {
            get => _workload;
            set => SetProperty(ref _workload, value);
        }

        private bool _isWorking;
        public bool IsWorking
        {
            get => _isWorking;
            set
            {
                if (SetProperty(ref _isWorking, value))
                    CommandManager.InvalidateRequerySuggested(); // refresh CanExecute of the buttons
            }
        }

        // temporarily accumulates reactions from neighbors while CrazyAction is underway
        private List<string>? _buffer;

        // one shared token source for all calculations of the current run
        private CancellationTokenSource? _cts;

        // ===== Vol.3: data for comparing the two modes =====
        private record Job(IHeavyWorker Worker, RobotSnapshot Snapshot);
        private record RunInfo(string Input, long Ms, List<WorkResult> Results);

        private RunInfo? _seqRun;
        private RunInfo? _parRun;

        // ===== Commands =====
        public RelayCommand AddCommand { get; }
        public RelayCommand RemoveCommand { get; }
        public RelayCommand CrazyActionCommand { get; }
        public RelayCommand TeachCommand { get; }
        public RelayCommand QuizCommand { get; }
        public RelayCommand RechargeCommand { get; }
        public RelayCommand SortByNameCommand { get; }
        public RelayCommand StartSequentialCommand { get; }
        public RelayCommand StartParallelCommand { get; }
        public RelayCommand CancelCommand { get; }
        // ===== Vol.4 commands =====
        public RelayCommand SaveCommand { get; }
        public RelayCommand LoadCommand { get; }
        public RelayCommand ChangeGroupCommand { get; }
        public RelayCommand NewWorldCommand { get; }

        public MainViewModel(IWorldStorage storage, IFileDialogService dialogs)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
            {
                ReplaceWorld(WorldFactory.CreateEmpty());

                // Starting robots from Vol.1
                ResetWorld();

                AddCommand = new RelayCommand(
                    _ =>
                    {
                        string name = NewRobotName.Trim();
                        SelectedRepository!.Create(name);
                        AppendLog($"Robot {name} added to {SelectedRepository.Name}.");
                        NewRobotName = "";
                        RefreshRobots();
                        RefreshRobotSelections();
                    },
                    _ => SelectedRepository != null
                         && !string.IsNullOrWhiteSpace(NewRobotName)
                         && !NewRobotName.Trim().All(char.IsDigit));

                RemoveCommand = new RelayCommand(
                    _ =>
                    {
                        var robot = SelectedRobot!;
                        SelectedRepository!.Remove(robot);
                        AppendLog($"{robot.Name} removed from AI Academy.");
                        RefreshRobots();
                        RefreshRobotSelections();
                    },
                    _ => SelectedRepository != null && SelectedRobot != null);

                CrazyActionCommand = new RelayCommand(
                    _ =>
                    {
                        _buffer = new List<string>();
                        string action = SelectedRobot!.CrazyAction();   // neighbors' reactions go to the buffer
                        var reactions = _buffer;
                        _buffer = null;

                        AppendLog(action);                              // the action itself first
                        foreach (var line in reactions)                 // then the reactions
                            AppendLog(line);
                    },
                    _ => SelectedRobot != null);

                TeachCommand = new RelayCommand(
                    _ => AppendLog(SelectedRobot!.Teach()),
                    _ => SelectedRobot != null);

                QuizCommand = new RelayCommand(
                    _ => AppendLog(((IQuizCreator)SelectedRobot!).CreateQuiz()),
                    _ => SelectedRobot is IQuizCreator);

                RechargeCommand = new RelayCommand(
                    _ => AppendLog(((IRechargeable)SelectedRobot!).Recharge()),
                    _ => SelectedRobot is IRechargeable);

                SortByNameCommand = new RelayCommand(_ =>
                {
                    var keep = SelectedRobot;

                    // LINQ: sort by name (OrderBy), once per button press
                    var sorted = Robots.OrderBy(r => r.Name).ToList();

                    Robots.Clear();
                    foreach (var robot in sorted)
                        Robots.Add(robot);

                    SelectedRobot = keep;
                });

                // ===== Vol.3 =====
                CancelCommand = new RelayCommand(
                    _ => _cts?.Cancel(),
                    _ => IsWorking);

                StartSequentialCommand = new RelayCommand(
                    async _ => await RunAsync(parallel: false),
                    _ => !IsWorking);

                StartParallelCommand = new RelayCommand(
                    async _ => await RunAsync(parallel: true),
                    _ => !IsWorking);
                StartParallelCommand = new RelayCommand(
    async _ => await RunAsync(parallel: true),
    _ => !IsWorking);

                // ===== Vol.4 =====
                SaveCommand = new RelayCommand(
                    async _ => await SaveWorldAsync(),
                    _ => !IsWorking);

                LoadCommand = new RelayCommand(
                    async _ => await LoadWorldAsync(),
                    _ => !IsWorking);
                ChangeGroupCommand = new RelayCommand(
    _ =>
    {
        var robot = SelectedRobot!;
        string oldGroup = robot.Group;
        robot.Group = NewGroupName;
        AppendLog($"{robot.Name} moved from group {oldGroup} to {robot.Group}.");
        NewGroupName = "";
    },
    _ => SelectedRobot != null && !string.IsNullOrWhiteSpace(NewGroupName));

                NewWorldCommand = new RelayCommand(
    _ =>
    {
        ResetWorld();
        AppendLog("New world created with the starting robots (not saved yet).");
    },
    _ => !IsWorking);

                RefreshRobots();
                AppendLog($"Storage implementation (from DI): {StorageName}");
            }
        }   // <- end of the constructor
            // File storage needs a file selected by the user; the database does not.
        private bool UsesFiles => _storage is FileWorldStorage;

        private string? AskPath(bool forSave)
        {
            if (!UsesFiles)
                return "LocalDB";   // only used in log messages

            return forSave ? _dialogs.ShowSaveDialog() : _dialogs.ShowOpenDialog();
        }
        private async Task SaveWorldAsync()
        {
            string? path = AskPath(forSave: true);
            if (path == null) return;   // cancelled by the user

            IsWorking = true;
            try
            {
                var dto = WorldMapper.ToDto(Repositories);
                await _storage.SaveAsync(dto, path);
                AppendLog($"SAVED {dto.Robots.Count} robots to {path} ({StorageName}).");
            }
            catch (Exception ex)
            {
                ReportError("Save failed", ex);
            }
            finally
            {
                IsWorking = false;
            }
        }

        private async Task LoadWorldAsync()
        {
            string? path = AskPath(forSave: false);
            if (path == null) return;   // cancelled by the user

            IsWorking = true;
            try
            {
                // 1) read the file  2) validate and build a new world  3) replace the current world
                var dto = await _storage.LoadAsync(path);
                var newWorld = WorldMapper.FromDto(dto);
                ReplaceWorld(newWorld);

                int count = newWorld.Sum(r => r.Robots.Count());
                AppendLog($"LOADED {count} robots from {path} ({StorageName}).");
            }
            catch (Exception ex)
            {
                // the current world has not been modified
                ReportError("Load failed, the current world was kept", ex);
            }
            finally
            {
                IsWorking = false;
            }
        }

        private void ReportError(string title, Exception ex)
        {
            AppendLog($"ERROR: {title}: {ex.Message}");
            _dialogs.ShowError(title, ex.Message);
        }

            
        // ===================== Vol.3: heavy work =====================

        // Snapshots are taken on the UI thread at the moment the button is pressed.
        // The background calculations work only with these copies.
        private List<Job> GetJobs() =>
            RobotSelections
                .Where(x => x.IsSelected && x.Robot is IHeavyWorker)
                .Select(x => new Job(
                    (IHeavyWorker)x.Robot,
                    new RobotSnapshot
                    {
                        Name = x.Robot.Name,
                        TypeName = x.Robot.TypeName,
                        BatteryLevel = x.Robot.BatteryLevel
                    }))
                .ToList();

        private async Task RunAsync(bool parallel)
        {
            IsWorking = true;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            try
            {
                int workload = Workload;
                if (workload <= 0)
                {
                    AppendLog("Workload must be greater than 0.");
                    return;
                }

                var jobs = GetJobs();
                if (jobs.Count == 0)
                {
                    AppendLog("Select at least one robot.");
                    return;
                }

                string mode = parallel ? "PARALLEL" : "SEQUENTIAL";
                AppendLog($"--- {mode} | {jobs.Count} robots | workload {workload} ---");

                var results = new List<WorkResult>();
                var total = Stopwatch.StartNew();

                if (parallel)
                {
                    // start all calculations at once, then wait for all of them
                    var tasks = jobs
                        .Select(j => j.Worker.DoHeavyWorkAsync(j.Snapshot, workload, token))
                        .ToList();

                    results = (await Task.WhenAll(tasks)).ToList();
                    total.Stop();

                    foreach (var r in results)
                        LogResult(r);
                }
                else
                {
                    foreach (var j in jobs)
                    {
                        // wait for one robot to finish before the next one starts
                        var r = await j.Worker.DoHeavyWorkAsync(j.Snapshot, workload, token);
                        results.Add(r);
                        LogResult(r);
                    }
                    total.Stop();
                }

                AppendLog($"{mode} TOTAL: {total.ElapsedMilliseconds} ms");

                // for the comparison keep only runs that were not cancelled
                bool cancelled = results.Any(r => r.Status == "Cancelled");
                string key = $"{workload}|" +
                             string.Join(",", jobs.Select(j => $"{j.Snapshot.Name}:{j.Snapshot.BatteryLevel}"));

                var run = cancelled ? null : new RunInfo(key, total.ElapsedMilliseconds, results);
                if (parallel) _parRun = run; else _seqRun = run;

                CompareRuns();
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                IsWorking = false;
            }
        }

        private void LogResult(WorkResult r)
        {
            string info = r.Status switch
            {
                "Success" => $"result = {r.Result}",
                "Error" => $"error: {r.ErrorMessage}",
                _ => "stopped by user"
            };

            AppendLog($"{r.RobotName} | {r.Status} | {info} | {r.DurationMs} ms");
        }

        // Compares the last sequential and parallel runs if they had the same input
        private void CompareRuns()
        {
            if (_seqRun is null || _parRun is null || _seqRun.Input != _parRun.Input)
                return;

            string Sig(WorkResult r) => $"{r.RobotName}|{r.Status}|{r.Result}";

            bool same = _seqRun.Results.Select(Sig)
                .SequenceEqual(_parRun.Results.Select(Sig));

            AppendLog($"COMPARE: sequential {_seqRun.Ms} ms vs parallel {_parRun.Ms} ms | same results: {same}");
        }

        // Rebuilds the checkbox list; keeps the checked state of robots that already existed
        private void RefreshRobotSelections()
        {
            var oldState = RobotSelections.ToDictionary(x => x.Robot, x => x.IsSelected);
            RobotSelections.Clear();

            foreach (var robot in Repositories
                         .SelectMany(r => r.Robots)
                         .Where(r => r is IHeavyWorker))
            {
                RobotSelections.Add(new RobotSelection
                {
                    Robot = robot,
                    IsSelected = oldState.TryGetValue(robot, out var selected) ? selected : true
                });
            }
        }

        // ===================== Vol.4: world replacement =====================

        // Replaces the whole world and notifies the UI.
        // Called at startup and after a successful load.
        private void ReplaceWorld(IReadOnlyList<IRepositoryEntry> newRepositories)
        {
            // move the log subscription from the old repositories to the new ones
            foreach (var repo in Repositories)
                repo.Logged -= AppendLog;
            foreach (var repo in newRepositories)
                repo.Logged += AppendLog;

            string? selectedName = SelectedRepository?.Name;

            Repositories = newRepositories;

            // results of previous runs belong to the old world
            _seqRun = null;
            _parRun = null;

            RobotSelections.Clear();
            RefreshRobotSelections();

            // keep the same repository selected; reset first so the list is always refreshed
            _selectedRepository = null;
            SelectedRepository = newRepositories.FirstOrDefault(r => r.Name == selectedName)
                                 ?? newRepositories.FirstOrDefault();
            RefreshRobots();
        }
        // Creates the starting world from Vol.1 and makes it the current world.
        private void ResetWorld()
        {
            var world = WorldFactory.CreateEmpty();
            ReplaceWorld(world);   // connect the log first, so greetings are shown

            world[0].Create("Albert");
            world[1].Create("Luna");
            world[2].Create("Nova");
            world[3].Create("Marcus");
            world[4].Create("Picasso");
            world[5].Create("Mozart");
            world[6].Create("Bolt");

            RefreshRobots();
            RefreshRobotSelections();
        }
        // ===================== Robots list =====================

        // Selected repository's robots + LINQ: Where
        private void RefreshRobots()
        {
            var keep = SelectedRobot;

            Robots.Clear();
            if (SelectedRepository == null)
            {
                RefreshSummary();
                return;
            }

            IEnumerable<RobotTeacher> query = SelectedRepository.Robots;

            // LINQ: searching by name (Where)
            if (!string.IsNullOrWhiteSpace(SearchText))
                query = query.Where(r =>
                    r.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            foreach (var robot in query)
                Robots.Add(robot);

            SelectedRobot = keep != null && Robots.Contains(keep) ? keep : null;

            RefreshSummary();
        }

        // LINQ: number of robots per type and per group (GroupBy), from all repositories
        private void RefreshSummary()
        {
            var all = Repositories.SelectMany(r => r.Robots).ToList();

            var byType = all
                .GroupBy(robot => robot.TypeName)
                .Select(g => $"{g.Key}: {g.Count()} ({string.Join(", ", g.Select(r => r.Name))})");

            var byGroup = all
                .GroupBy(robot => robot.Group)
                .OrderBy(g => g.Key)
                .Select(g => $"Group {g.Key}: {string.Join(", ", g.Select(r => r.Name))}");

            SummaryText = string.Join(Environment.NewLine, byType.Concat(new[] { "" }).Concat(byGroup));
        }

        private void AppendLog(string message)
        {
            if (_buffer != null)
            {
                _buffer.Add(message);
                return;
            }

            LogText += message + Environment.NewLine;
            RefreshSummary();
        }

        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler? PropertyChanged;

        private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            return true;
        }
    }
}