# Fitness Tracker

A C# Windows Forms application for the NCC Education 1148-1 object-oriented programming assignment.

## Requirements
- Windows 10/11 and the .NET 9 SDK.
- Visual Studio 2022 with the .NET desktop development workload, or the .NET CLI.

## Run
Open FitnessTracker.csproj in Visual Studio and press F5, or run:

```powershell
dotnet restore
dotnet run
```

The application stores accounts and activity history in the user's Local Application Data folder, under FitnessTracker/users.json.

## Account rules
- Username: letters and numbers only.
- Password: exactly 12 characters, including at least one uppercase and one lowercase letter.
- Passwords are stored as salted PBKDF2-SHA256 hashes, never as plaintext.
- Five consecutive incorrect passwords trigger a one-minute lockout.

## Activities and metrics

| Activity | Metric 1 | Metric 2 | Metric 3 |
|---|---|---|---|
| Walking | Steps | Distance (km) | Time (minutes) |
| Swimming | Number of laps | Time (minutes) | Average heart rate (bpm) |
| Running | Distance (km) | Time (minutes) | Average heart rate (bpm) |
| Cycling | Distance (km) | Time (minutes) | Average speed (km/h) |
| Yoga | Time (minutes) | Sessions | Intensity (1-3) |
| Strength training | Time (minutes) | Sets | Intensity (1-3) |

## Calorie estimate
The program uses the MET estimate: Calories = MET × body weight (kg) × duration (hours). MET intensity bands are estimated from pace, speed, heart rate or user-selected intensity. This is an educational estimate, not a medical measurement. For the assignment report, research and cite the MET values used and explain the assumptions.

## OOP structure
- FitnessActivity is the abstract base class.
- Six concrete activity classes override activity names, metric labels, duration and MET selection.
- ActivityFactory creates the selected activity.
- AuthenticationService handles registration, password verification and login lockout.
- FitnessService handles goals, calorie totals and goal achievement.
- JsonDataStore isolates persistence from the GUI.
- LoginForm, RegisterForm and DashboardForm provide the Windows Forms interface.

## Build and automated tests

On Windows with the .NET 9 SDK:

```powershell
dotnet restore FitnessTracker.csproj
dotnet build FitnessTracker.csproj --configuration Release
dotnet test Tests/FitnessTracker.Tests.csproj --configuration Release
```

The xUnit suite covers activity creation/calculation, invalid metrics, registration, duplicate usernames, login lockout, goal calculations and JSON persistence. GitHub Actions is configured in `.github/workflows/dotnet.yml` to build and test on Windows. Check the Actions tab for the actual run result; a workflow file being present does not itself prove that tests passed.

## Class diagram

A manually authored diagram is provided at [docs/fitness-tracker-class-diagram.svg](docs/fitness-tracker-class-diagram.svg). It was drawn from the class responsibilities and relationships, not generated from source code.

## Assignment reminder
This repository contains the application implementation. The separate 1,500-word submission still needs the implemented test plan/results and a manually prepared UML class diagram with the required justifications. Build and test on Windows before submitting.
