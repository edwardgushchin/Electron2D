try
{
    if (args.Length != 0)
    {
        BrowserUserFileChecks.Run(args[0], args[1]);
        if (args[0] != "write")
        {
            return 0;
        }
    }

    Console.WriteLine("Browser SDL initialization");
    SDL3.SDL.SetMainReady();
    ContractChecks.Run();
    NativeFontPrecisionTests.Run(FontTestFixtures.OpenSans, FontTestFixtures.Arabic);
    NativeTextBreakTests.Run();
    ImageCodecTests.Run();
    await BrowserNativeChecks.RunAsync();
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 1;
}
