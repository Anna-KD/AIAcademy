# AI Academy (Crazy Universe Vol.5)
 
## Description
 
AI Academy is a humorous WPF application where robot teachers perform different actions and consume battery power.
Vol.2 extended Vol.1 with generic repositories, events, LINQ and the MVVM pattern.
Vol.3 added CPU-heavy calculations that run in the background (sequential and parallel), with cancellation and error handling.
Vol.4 added saving and loading of the world state: JSON and XML files, a LocalDB database (ADO.NET) and dependency injection.
Vol.5 adds a storage based on EF Core with migrations, and a small refactoring by SOLID and DDD principles.
 
The project demonstrates:
 
- Inheritance, interfaces and polymorphism
- Generics (`IRepository<T>`, `Repository<T>` with `where T : RobotTeacher`)
- Events and reactions between objects
- LINQ (Where, OrderBy, GroupBy)
- MVVM (Model, ViewModel, View with bindings and commands)
- async/await, `Task.Run`, `Task.WhenAll`, `CancellationToken`, `Stopwatch` (Vol.3)
- Saving to JSON and XML, dependency injection, LocalDB with ADO.NET (Vol.4)
- EF Core with TPH inheritance mapping and migrations, SOLID and DDD (Vol.5)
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
 
## Vol.5: EF Core and architecture
 
### EF Core storage
 
`EfWorldStorage` is a third implementation of the same `IWorldStorage` contract.
The ViewModel did not change: only the line in `App.xaml.cs` selects EF Core or ADO.NET.
 
| Class | Purpose |
|---|---|
| `AcademyDbContext` | EF Core context with the `Robots` table |
| `RobotTeacherConfiguration` | Table settings: key, lengths, checks, inheritance mapping |
| `EfWorldStorage` | Saves and loads the world with EF Core |
| `AcademyDbContextFactory` | Used only by the EF tools to create migrations |
| `Migrations/InitialCreate` | Creates the database and the `Robots` table |
 
EF Core saves the robot classes themselves (`MathTeacherBot`, `ArtTeacherBot`, ...).
Saving deletes the old world and adds the new one inside one transaction, so the robots and their groups are saved as one complete operation.
 
### Inheritance mapping: TPH
 
TPH (Table Per Hierarchy) is used: all seven robot classes are stored in **one** table `Robots`.
The column `Type` (discriminator) tells EF Core which class to create when loading:
 
| Id | Type | Name | BatteryLevel | ReactionCount | Group |
|---|---|---|---|---|---|
| 749f... | Math | Albert | 80 | 0 | Morning |
| 6e37... | Art | Picasso | 100 | 1 | Default |
 
Why TPH: the robot subclasses have no fields of their own. All data (ID, name, battery, reactions, group) is in `RobotTeacher`; the subclasses differ only in behaviour (methods).
With TPT or TPC there would be seven extra tables that are empty or repeat the same columns. TPH is simpler and loads without JOINs.
 
The discriminator values (`Math`, `Art`, ...) are taken from `WorldFactory`, so the list of robot types exists in one place.
 
### Domain rules
 
Rules are kept in the domain (Core), and the ViewModel only asks the domain:
 
| Rule | Protected by | ViewModel uses |
|---|---|---|
| A group name is 1-50 characters long | `GroupName` constructor; a robot changes its group only through `ChangeGroup(GroupName)` | `GroupName.IsValid(...)` |
| A robot name is not empty and not only digits | `RobotTeacher` constructor | `RobotTeacher.IsValidName(...)` |
| Battery is 0-100; Crazy Action needs at least 20% | `RobotTeacher` and robot methods | nothing (only shows the result) |
 
Before Vol.5 the "only digits" rule was written in the ViewModel (`CanExecute` of Add), and the group could be set directly (`robot.Group = ...`).
 
### Entity, value object, aggregate
 
- **Entity:** `RobotTeacher`. It has its own identity (`Id`). A robot stays the same robot even when its name, battery or group changes.
- **Value object:** `GroupName`. It has no ID and is defined only by its value: two `GroupName("Morning")` are equal. It checks its own rule and cannot be created with an invalid value. EF Core stores it as a text column (`HasConversion`).
- **Aggregate:** a department, i.e. one `Repository<T>` with its robots (for example the Math department). The rules "new robot is greeted", "removed robot is unsubscribed" and "neighbours react to Crazy Action" work only inside one department. Robots are added and removed only through the repository, so these rules cannot be skipped.
### SOLID refactoring: before and after
 
**Single Responsibility Principle.** Before, `MainViewModel` also built the world: it knew all robot types and created their repositories.
 
Before (`MainViewModel` constructor):
 
```csharp
Repositories = new List<IRepositoryEntry>
{
    new RepositoryEntry<MathTeacherBot>("Math", n => new MathTeacherBot(n)),
    new RepositoryEntry<LanguageTeacherBot>("Language", n => new LanguageTeacherBot(n)),
    // ... all seven types
};
```
 
After: the list of robot types is in one class, `WorldFactory`. The ViewModel only calls it:
 
```csharp
ResetWorld();   // uses WorldFactory.CreateEmpty()
```
 
The same list is used by the ViewModel, the file and database loading (`WorldMapper`) and the EF Core inheritance mapping.
To add a new robot type, only `WorldFactory` needs to be changed.
 
**Dependency Inversion Principle.** The ViewModel depends on the interface `IWorldStorage`, not on JSON, XML, ADO.NET or EF Core classes. The implementation is chosen in `App.xaml.cs`.
 
### ViewModel
 
`MainViewModel` contains no SQL, no EF Core settings and no copies of domain rules.
SQL is in `SqlWorldStorage`, EF Core settings are in `RobotTeacherConfiguration` and `App.xaml.cs`, and the rules are in `RobotTeacher` and `GroupName`.
 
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
| `SqlWorldStorage` | LocalDB database `AIAcademyDb` (ADO.NET) |
| `EfWorldStorage` | LocalDB database `AIAcademyEfDb` (EF Core, Vol.5) |
 
The storage is selected in `App.xaml.cs` (see *Dependency injection*):
 
| `StorageKind` | Save / Load |
|---|---|
| `Files` | A dialog opens and the user chooses a `.json` or `.xml` file (for example on the Desktop). |
| `AdoNet` | No dialog. The world is saved to and loaded from `AIAcademyDb` with ADO.NET. |
| `EfCore` | No dialog. The world is saved to and loaded from `AIAcademyEfDb` with EF Core. |
 
The file dialog is shown by `FileDialogService`, not by the ViewModel.
 
### Database
 
Two tables (script: `AIAcademy.Core/Database/CreateTables.sql`):
 
- `Groups`: group ID and name.
- `Robots`: robot data and `GroupId`, a foreign key to `Groups`.
SQL commands use parameters. Saving is done in one transaction: if something fails, nothing is changed in the database.
 
### Dependency injection
 
The storage is selected at startup in `App.xaml.cs`:
 
```csharp
private static readonly StorageKind Storage = StorageKind.EfCore;   // Files, AdoNet or EfCore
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
NuGet packages are restored automatically: `Microsoft.Data.SqlClient`, `Microsoft.EntityFrameworkCore.SqlServer`, `.Design`, `.Tools` (Core) and `Microsoft.Extensions.DependencyInjection` (WPF).
 
The storage is selected in `App.xaml.cs`: `StorageKind.Files`, `StorageKind.AdoNet` or `StorageKind.EfCore`.
 
### LocalDB setup (ADO.NET)
 
1. Install LocalDB: Visual Studio Installer → Modify → Individual components → **SQL Server Express LocalDB** (and **SQL Server Data Tools**).
   Check in the command prompt: `sqllocaldb info` shows `MSSQLLocalDB`.
2. In Visual Studio: **View → SQL Server Object Explorer** → `(localdb)\MSSQLLocalDB` → **Databases** → **Add New Database** → `AIAcademyDb`.
3. Right-click `AIAcademyDb` → **New Query**, paste `AIAcademy.Core/Database/CreateTables.sql` and run it.
4. The connection string is in `App.xaml.cs`:
   `Server=(localdb)\MSSQLLocalDB;Database=AIAcademyDb;Trusted_Connection=True;TrustServerCertificate=True;`
5. Set `StorageKind.AdoNet` in `App.xaml.cs`.
### EF Core database setup
 
1. LocalDB must be installed (step 1 above).
2. Open **Tools → NuGet Package Manager → Package Manager Console** and choose `AIAcademy.Core` as the default project.
3. Run:
   `Update-Database -Project AIAcademy.Core -StartupProject AIAcademy.Core`
   EF Core creates the database `AIAcademyEfDb` and the table `Robots` from the migrations. No SQL script is needed.
4. The connection string is in `AcademyDbContextFactory.DefaultConnectionString`:
   `Server=(localdb)\MSSQLLocalDB;Database=AIAcademyEfDb;Trusted_Connection=True;TrustServerCertificate=True;`
5. Set `StorageKind.EfCore` in `App.xaml.cs`.
If the model changes, create a new migration and update the database:
`Add-Migration <Name> -Project AIAcademy.Core -StartupProject AIAcademy.Core -OutputDir Persistence/EfCore/Migrations`
 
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
5. Set `StorageKind.AdoNet`, save to LocalDB, restart and load: the same state is restored.
### Vol.5 demo
 
1. Set `StorageKind.EfCore` in `App.xaml.cs` and start the application: `Storage: EfWorldStorage` is shown.
2. Add a robot, use Crazy Action, change a group, press **Save**.
3. Restart and press **Load**: the same IDs, types, fields and groups are restored, and Crazy Action reactions work.
4. SQL Server Object Explorer → `AIAcademyEfDb` → `dbo.Robots` → **View Data**: one table, the `Type` column shows the class of each robot (TPH).
5. Domain rules: a name of only digits (`123`) or a group of only spaces cannot be entered (the buttons are disabled by rules from the domain).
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
 
- Robot names cannot be empty or consist only of digits (`RobotTeacher.IsValidName`).
- Add, Delete, Teach and Crazy Action are disabled when there is no valid input or selection.
- Sequential and Parallel are disabled while a calculation is running; Cancel is enabled only while it is running.
- Workload must be greater than 0, and at least one robot must be selected.
- A group name must be 1-50 characters long (`GroupName`). Change group is enabled only when a robot is selected and the name is valid.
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
In Vol.5 the world can also be saved and loaded with EF Core.
 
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
23. EF Core: save, restart and load restore the same IDs, types, fields and groups.
24. EF Core: the `Robots` table contains all robot types with the `Type` discriminator (TPH).
25. Switching `StorageKind` changes between files, ADO.NET and EF Core without changes in the ViewModel.
26. A robot name of only digits and an empty group name are rejected by the domain rules.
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
 