#include <CoreMIDI/CoreMIDI.h>
#include <mach/mach_time.h>
#include <stddef.h>

_Static_assert(offsetof(MIDIEventList, packet) == 8, "CoreMIDI event list header");
_Static_assert(offsetof(MIDIEventPacket, wordCount) == 8, "CoreMIDI packet word count");
_Static_assert(offsetof(MIDIEventPacket, words) == 12, "CoreMIDI packet word offset");

OSStatus e2d_midi_client(MIDIClientRef *client)
{
    return MIDIClientCreate(CFSTR("Electron2D virtual MIDI test"), NULL, NULL, client);
}

OSStatus e2d_midi_source(MIDIClientRef client, const char *name, MIDIEndpointRef *source)
{
    CFStringRef label = CFStringCreateWithCString(NULL, name, kCFStringEncodingUTF8);
    if (!label) {
        return kMIDIUnknownError;
    }
    OSStatus status = MIDISourceCreateWithProtocol(client, label, kMIDIProtocol_1_0, source);
    CFRelease(label);
    return status;
}

OSStatus e2d_midi_send(MIDIEndpointRef source, const UInt32 *words, UInt32 count)
{
    MIDIEventList list;
    MIDIEventPacket *packet = MIDIEventListInit(&list, kMIDIProtocol_1_0);
    MIDITimeStamp now = mach_absolute_time();
    for (UInt32 index = 0; index < count; ++index) {
        // Put the last message in a separate packet to exercise variable packet strides.
        MIDITimeStamp time = now + (index != 0 && index == count - 1);
        packet = MIDIEventListAdd(&list, sizeof(list), packet, time, 1, &words[index]);
        if (!packet) {
            return kMIDIUnknownError;
        }
    }
    return MIDIReceivedEventList(source, &list);
}
