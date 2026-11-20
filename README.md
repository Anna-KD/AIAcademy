# AI Academy (Crazy Universe Vol.4)
 
## Description
 
AI Academy is a humorous WPF application where robot teachers perform different actions and consume battery power.
Vol.2 extended Vol.1 with generic repositories, events, LINQ and the MVVM pattern.
Vol.3 added CPU-heavy calculations that run in the background (sequential and parallel), with cancellation and error handling.
Vol.4 adds saving and loading of the world state: JSON and XML files, a LocalDB database (ADO.NET) and dependency injection.
 
The project demonstrates:
 
- Inheritance, interfaces and polymorphism
- Generics (`IRepository<T>`, `Repository<T>` with `where T : RobotTeacher`)
- Events and reactions between objects
- LINQ (Where, OrderBy, GroupBy)
- MVVM (Model, ViewModel, View with bindings and commands)
- async/await, `Task.Run`, `Task.WhenAll`, `CancellationToken`, `Stopwatch` (Vol.3)
- Saving to JSON and XML, dependency injection, LocalDB with ADO.NET (Vol.4)
## World
 
All robot teachers inherit from the abstract class `RobotTeacher`.
 
| Type | Repository | Added in |
|---|---|---|
| MathTeacherBot | `Repository<MathTeacherBot>` | Vol.1 |
| LanguageTeacherBot | `Repository<LanguageTeacherBot>` | Vol.1 |
| ScienceTeacherBot | `Repository<ScienceTeacherBot>` | Vol.1 |
| HistoryTeacherBot | `Repository<HistoryTeacherBot>` | Vol.1 (partner) |
| ArtTeacherBot | `Repository<ArtTeacherBot>` | Vol.2 (partner) |
| MusicTeacherBot | `Repository<MusicTeacherBot>` | Vol.2 (partner) |
| SportTeacherBot | `Repository<SportTeacherBot>` | Vol.2 (partner) |
 
Each robot type has its own repository. The list of all types and their repositories is defined in one place: `WorldFactory.CreateEmpty()`.
 
## Interfaces
 
- `IQuizCreator`: the robot can create a quiz.
- `IRechargeable`: the robot can recharge its battery.
- `IHeavyWorker` (Vol.3): the robot can run a CPU-heavy calculation on a snapshot of its data.
All seven types implement `IQuizCreator` and `IRechargeable`. A robot that does not implement an interface would have the matching button disabled (`CanExecute`).
`IHeavyWorker` is implemented by `MathTeacherBot`, `LanguageTeacherBot` and `ScienceTeacherBot`.
 
## Object State
 
Each robot has an ID, a name, a battery level (0-100), a reaction counter and a group.
The battery level changes when actions are performed.
 
| Action | Battery |
|---|---|
| Teach | -10 |
| Create Quiz | -5 |
| Crazy Action | -20 |
| Reaction to a neighbour's Crazy Action | -5 (all types) |
| Recharge | restores to 100% |
 
Robots cannot perform actions when the battery level is insufficient.
Every reaction to a neighbour's Crazy Action also increases the robot's reaction counter (`ReactionCount`) by 1.
Heavy calculations (Vol.3) do not change the battery level.
 
## Vol.4: Saving and loading the world
 
### What is saved
 
For every robot: ID, type, name, battery level, reaction count and group.
Windows, commands and event subscriptions are not saved.
After loading, the robots are added to their `Repository<T>` again, so the Crazy Action reactions work automatically.
 
### How it works
 
- `WorldDto` and `RobotDto` contain only data for saving.
- `WorldMapper` converts the world to a DTO and back. When loading, it checks the data (name, ID, type, battery 0-100) and builds a new world.
- The current world is replaced only if the data is correct. Otherwise an error message is shown and the current world stays unchanged.
### Storages
 
All storages use the same interface `IWorldStorage` (`SaveAsync`, `LoadAsync`).
 
| Class | Saves to |
|---|---|
| `JsonWorldStorage` | `.json` file |
| `XmlWorldStorage` | `.xml` file |
| `FileWorldStorage` | chooses JSON or XML by the file extension |
| `SqlWorldStorage` | LocalDB database (ADO.NET) |
 
The application works in one of two modes. The mode is selected in `App.xaml.cs` (see *Dependency injection*):
 
| Mode | `UseDatabase` | Save / Load |
|---|---|---|
| Files | `false` | A dialog opens and the user chooses a `.json` or `.xml` file (for example on the Desktop). |
| Database | `true` | No dialog. The world is saved to and loaded from the LocalDB database `AIAcademyDb`. |
 
The file dialog is shown by `FileDialogService`, not by the ViewModel.
 
### Database
 
Two tables (script: `AIAcademy.Core/Database/CreateTables.sql`):
 
- `Groups`: group ID and name.
- `Robots`: robot data and `GroupId`, a foreign key to `Groups`.
SQL commands use parameters. Saving is done in one transaction: if something fails, nothing is changed in the database.
 
### Dependency injection
 
The storage is selected at startup in `App.xaml.cs`:
 
```csharp
private static readonly bool UseDatabase = true;   // true = LocalDB, false = JSON/XML
```
 
`MainViewModel` gets `IWorldStorage` through its constructor and does not know which storage is used.
The selected storage is shown under the Save/Load buttons.
 
### Other changes
 
- `RobotTeacher`: new `Id`, `Group`, `RestoreState` (for loading) and `HandleCrazyAction` (counts reactions).
- New buttons: **New** (starting world), **Save**, **Load**, **Change group**.
- The Summary also shows robots per group.
## Vol.3: CPU-heavy processing
 
### Calculations
 
Each calculation is a simple loop whose length is set by **Workload**.
 
| Robot type | What it calculates | Result for Workload = 1 000 000 000 |
|---|---|---|
| MathTeacherBot | Sum of all numbers up to Workload that are divisible by 3 or 5 | 233 333 334 166 666 656 |
| LanguageTeacherBot | Total number of letters in Workload words (word length 3-10) | 6 500 000 000 |
| ScienceTeacherBot | Number of perfect squares (1, 4, 9, 16...) up to Workload | 31 622 |
 
### Snapshot
 
When Sequential or Parallel is pressed, the ViewModel creates a `RobotSnapshot` (name, type, battery level) for every selected robot on the UI thread.
The background calculation works only with this copy and never touches the live robot object.
 
### Two modes
 
- **Sequential:** the robots are processed one by one. The ViewModel awaits each robot before the next one starts.
- **Parallel:** all calculations are started with `Task.Run` (inside `HeavyWorkRunner`) and awaited together with `Task.WhenAll`.
Both modes use the same input (selected robots, snapshots and Workload). The total time of each run is measured with `Stopwatch`.
After both modes were run with the same input, the log shows a `COMPARE` line with both times and whether the results are identical.
The UI stays responsive while the calculation is running.
 
### Cancellation
 
The **Cancel** button cancels one shared `CancellationTokenSource`. Every loop iteration calls `token.ThrowIfCancellationRequested()`.
Robots that are still working get the status `Cancelled`; robots that already finished keep `Success`.
 
### Error handling
 
Every robot ends with one of three statuses: `Success`, `Error` or `Cancelled`.
An error of one robot is written to the report and the other robots continue.
Error demo: `LanguageTeacherBot` throws `Language database error: battery too low` when the battery level in its snapshot is below 30.
 
### Report
 
Each log line contains: robot name, status, result or error message, duration.
At the end of a run the total time is written (`SEQUENTIAL TOTAL` or `PARALLEL TOTAL`).
 
Example (Workload = 1 000 000 000):
 
- Sequential: Albert 6309 ms, Luna 5240 ms, Nova 8072 ms, total 19636 ms
- Parallel: total 11195 ms, `same results: True`
### New classes (Vol.3)
 
| Class | Project | Purpose |
|---|---|---|
| `IHeavyWorker` | Core | Interface: `DoHeavyWorkAsync(snapshot, workload, token)` |
| `WorkResult` | Core | Result of one robot: name, status, result, error message, duration |
| `RobotSnapshot` | Core | Copy of robot data taken when the calculation starts |
| `HeavyWorkRunner` | Core | Runs a calculation with `Task.Run`, `Stopwatch` and converts success / error / cancellation to `WorkResult` |
| `RobotSelection` | WPF | Wrapper for the checkbox list (robot + `IsSelected`) |
 
## How to run
 
1. Open `AIAcademy.sln` in Visual Studio.
2. Set `AIAcademy.WPF` as the startup project and press F5.
NuGet packages are restored automatically: `Microsoft.Data.SqlClient` (Core) and `Microsoft.Extensions.DependencyInjection` (WPF).
 
### LocalDB setup
 
1. Install LocalDB: Visual Studio Installer → Modify → Individual components → **SQL Server Express LocalDB** (and **SQL Server Data Tools**).
   Check in the command prompt: `sqllocaldb info` shows `MSSQLLocalDB`.
2. In Visual Studio: **View → SQL Server Object Explorer** → `(localdb)\MSSQLLocalDB` → **Databases** → **Add New Database** → `AIAcademyDb`.
3. Right-click `AIAcademyDb` → **New Query**, paste `AIAcademy.Core/Database/CreateTables.sql` and run it.
4. The connection string is in `App.xaml.cs`:
   `Server=(localdb)\MSSQLLocalDB;Database=AIAcademyDb;Trusted_Connection=True;TrustServerCertificate=True;`
5. Set `UseDatabase = true` in `App.xaml.cs`.
### Vol.3 demo
 
1. In the **Vol.3 Processing** block choose robots (checkboxes) and enter **Workload** (for example `1000000000`).
2. Press **Sequential** or **Parallel**. The result appears in the Activity Log.
3. Run both modes with the same robots and Workload to see the `COMPARE` line.
4. **Error demo:** select Luna, press Crazy Action 4 times (battery drops below 30), then start a calculation. Luna shows `Error`, the other robots finish with `Success`. Press Recharge to restore Luna.
5. **Cancel demo:** start a calculation and press **Cancel** in the first seconds. Robots that are still working show `Cancelled`.
Note: do not use Teach, Crazy Action or Recharge between the two runs if you want the `COMPARE` line, because they change the battery level and therefore the input.
 
### Vol.4 demo
 
1. Add a robot, use Crazy Action, change a group. Save to JSON and XML.
2. Restart the application and load each file: the same IDs, types, fields and groups are restored.
3. Use Crazy Action in the loaded world: the reactions work.
4. Load a broken file: an error is shown and the current world stays unchanged.
5. Set `UseDatabase = true`, save to LocalDB, restart and load: the same state is restored.
## World rules from Vol.2
 
### Events and reactions (Core)
 
All of this logic lives in `Repository<T>` and the models, not in the WPF code-behind.
 
- **Add:** existing robots of the same repository greet the new robot. The new robot does not greet itself.
- **Remove:** the remaining robots say goodbye. The removed robot is unsubscribed and no longer reacts.
- **CrazyAction:** `RobotTeacher.CrazyActionPerformed` is raised with `RobotEventArgs` (the robot that caused it). Other robots in the same repository react and lose battery. The actor does not react to itself.
- Robots in other repositories never react.
### LINQ
 
- **Where:** search robots by name.
- **OrderBy:** sort robots by name (A-Z).
- **GroupBy:** summary of robots per type and per group across all repositories.
### MVVM
 
- **Model (Core):** robots, repositories, events, reaction rules, heavy calculations, saving and loading.
- **ViewModel:** `MainViewModel` (selected repository and robot, lists, log, summary, Vol.3 run logic, save/load), `RelayCommand`.
- **View:** `MainWindow.xaml` uses bindings and commands only. The code-behind contains no business logic.
### Validation Rules
 
- Robot names cannot be empty.
- Robot names cannot consist only of digits.
- Add, Delete, Teach and Crazy Action are disabled when there is no valid input or selection.
- Sequential and Parallel are disabled while a calculation is running; Cancel is enabled only while it is running.
- Workload must be greater than 0, and at least one robot must be selected.
- Change group is enabled only when a robot is selected and a group name is entered.
### Crazy Actions
 
- **MathTeacherBot:** solves 100 equations in one second and becomes confused by 2 + 2.
- **LanguageTeacherBot:** translates one word into 20 languages and forgets the original.
- **ScienceTeacherBot:** creates glowing tea during an experiment.
- **HistoryTeacherBot:** confidently places a famous historical event in the wrong century.
- **ArtTeacherBot:** paints the entire classroom blue, including the desks and the door.
- **MusicTeacherBot:** plays a dramatic symphony on a broken piano.
- **SportTeacherBot:** organises a full marathon through the academy corridors.
## WPF Elements Used
 
- `ProgressBar`: shows the battery level of the selected robot.
- `ComboBox`: selects the repository.
- `ListBox`: shows robots of the selected repository.
- `CheckBox` list (`ItemsControl`): selects robots for the Vol.3 calculation.
- `ScrollViewer`: the right column scrolls when the window is small.
## Main Features
 
Users can select a repository and a robot, add and delete robots, teach, create quizzes, recharge, use Crazy Action, search, sort, view the summary and read the activity log.
In Vol.3 users can also choose robots and workload, run heavy calculations sequentially or in parallel, cancel them and read the report.
In Vol.4 users can change a robot's group, create a new starting world, and save and load the world to JSON, XML or a LocalDB database.
 
## Tested Use Cases
 
1. Teaching decreases battery by 10.
2. Quiz creation decreases battery by 5.
3. Crazy Action decreases battery by 20.
4. Recharge restores battery to 100%.
5. Adding a robot: only robots of the same repository greet it.
6. Crazy Action: only robots of the same repository react, and their battery decreases.
7. Removing a robot: the others say goodbye, and the removed robot no longer reacts.
8. Other repositories keep their state and log unchanged.
9. Search, sort A-Z and the summary work.
10. Invalid names are rejected.
11. The three partner types (Art, Music, Sport) work with add, remove and Crazy Action in the same way as the original types.
12. Sequential mode: robots are processed one by one, total time is about the sum of the robot times.
13. Parallel mode: total time is about the time of the slowest robot; results are identical to Sequential (`same results: True`).
14. Error: Luna with battery below 30 gets `Error`, the other robots finish with `Success`.
15. Cancel: robots that are still working get `Cancelled`, buttons become active again.
16. The UI stays responsive during the calculation.
17. A robot added or deleted in the UI appears in or disappears from the Vol.3 selection list.
18. Save and load JSON and XML: the same IDs, types, fields and groups are restored.
19. Crazy Action works in a loaded world.
20. A broken or wrong file shows an error; the current world stays unchanged.
21. Save and load with LocalDB restores the same state.
22. New creates the starting world; Load brings the saved world back.
## Team work (Vol.2)
 
A second student (arinashishkova) added three new robot types in a separate branch
(`feature/arina-new-teacher-bots`) and opened Pull Request #4 into `Vol.2`.
The pull request was reviewed, approved and merged by the main author.
 
| Type | TypeName | Crazy Action | Reaction to a neighbour's Crazy Action |
|---|---|---|---|
| ArtTeacherBot | Art Teacher | -20 battery, paints the classroom blue | -5 battery, adds colorful details |
| MusicTeacherBot | Music Teacher | -20 battery, plays a symphony on a broken piano | -5 battery, joins with a drum solo |
| SportTeacherBot | Sport Teacher | -20 battery, organises a marathon in the corridors | -5 battery, warms up to join |
 
Each new type:
 
- inherits `RobotTeacher` and implements `IQuizCreator` and `IRechargeable`;
- has its own `Teach()` with a battery check (-10);
- raises the `CrazyActionPerformed` event, so only robots of the same repository react;
- has its own `Repository<T>` registered in `WorldFactory`;
- has one starting robot.
## AI Usage
 
AI was used to help with project planning, code examples, problem solving, debugging, user interface improvements and documentation. All generated code was reviewed, tested and adapted for the final project by the student.
 