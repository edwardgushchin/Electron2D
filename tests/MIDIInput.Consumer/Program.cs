if (args is ["managed"]) MIDIInputTests.Managed();
else if (args is ["denied"]) MIDIInputTests.Unavailable(denied: true);
else if (args is ["unavailable"]) MIDIInputTests.Unavailable();
else if (args is ["windows-empty"]) MIDIInputTests.WindowsEmpty();
else if (args is ["coremidi", var producer]) MIDIInputTests.CoreMIDIVirtual(producer);
#if MIDI_FIXTURE_HOST
else if (args is ["winmm-fixture", var library]) MIDIFixtureHost.Run(library, coreMIDI: false);
else if (args is ["winmm-fixture-child", var resolvedLibrary]) MIDIInputTests.WinMMFixture(resolvedLibrary);
else if (args is ["coremidi-refusal", var refusal]) MIDIFixtureHost.Run(refusal, coreMIDI: true);
else if (args is ["coremidi-refusal-child", var resolvedRefusal]) MIDIInputTests.CoreMIDIRefusal(resolvedRefusal);
#endif
else if (args is [var fixture]) MIDIInputTests.Native(fixture);
else throw new ArgumentException("Supply a documented MIDI input test profile or the absolute ALSA fixture executable path.");
