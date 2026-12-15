using Curves3DChecks;

// Comprobaciones de la Persona 3: curvas, recorte y geometría 3D.
// Uso: dotnet run --project tests/Curves3DChecks
Console.OutputEncoding = System.Text.Encoding.UTF8;
var runner = new CheckRunner();
Matrix3Checks.Run(runner);
CurveChecks.Run(runner);
ClippingChecks.Run(runner);
Geometry3DChecks.Run(runner);
return runner.Finish();
