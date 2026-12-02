if (args is ["--readback", var driver])
{
    DepthReadbackChecks.Run(driver);
    return;
}

DepthTransfersTests.Run(args is [] ? null : args is [var directory] ? directory : throw new ArgumentException("Supply at most one shader directory."));
