using Curves3DChecks;

// Comprobaciones de la Persona 3: curvas, recorte y geometría 3D.
// Uso: dotnet run --project tests/Curves3DChecks
//   -- --images [carpeta]   guarda las escenas de prueba del informe
//   -- --wav archivo.wav    genera la señal sintética para probar el reproductor
Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args.Length > 0 && args[0] == "--images")
{
    Evidence.SaveImages(args.Length > 1 ? args[1] : "docs/capturas/persona3");
    return 0;
}
if (args.Length > 1 && args[0] == "--wav")
{
    Evidence.SaveWav(args[1]);
    return 0;
}

var runner = new CheckRunner();
Matrix3Checks.Run(runner);
CurveChecks.Run(runner);
ClippingChecks.Run(runner);
Geometry3DChecks.Run(runner);
VisualizerChecks.Run(runner);
return runner.Finish();
