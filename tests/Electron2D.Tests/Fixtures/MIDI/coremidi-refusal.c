#include <CoreMIDI/CoreMIDI.h>

static int refusal;
static MIDIClientRef live_client;
static MIDIPortRef live_port;
static int connections;
static unsigned int connection_attempts;

const CFStringRef kMIDIPropertyDisplayName = CFSTR("displayName");
const CFStringRef kMIDIPropertyName = CFSTR("name");
const CFStringRef kMIDIPropertyOffline = CFSTR("offline");

void e2d_midi_refuse(int step)
{
    refusal = step;
    connection_attempts = 0;
}

unsigned int e2d_midi_connection_attempts(void)
{
    return connection_attempts;
}

unsigned int e2d_midi_ownership(void)
{
    return (live_client != 0) | ((live_port != 0) << 1) | ((unsigned int)connections << 2);
}

OSStatus MIDIClientCreate(CFStringRef name, MIDINotifyProc notify, void *context, MIDIClientRef *client)
{
    if (!name || notify || context || live_client) {
        return kMIDIUnknownError;
    }
    if (refusal == 1) {
        return kMIDINotPermitted;
    }
    *client = live_client = 21;
    return noErr;
}

OSStatus MIDIClientDispose(MIDIClientRef client)
{
    if (!live_client || client != live_client || live_port) {
        return kMIDIInvalidClient;
    }
    live_client = 0;
    return noErr;
}

OSStatus MIDIInputPortCreateWithProtocol(MIDIClientRef client, CFStringRef name, MIDIProtocolID protocol,
                                       MIDIPortRef *port, MIDIReceiveBlock receive)
{
    if (!live_client || client != live_client || !name || protocol != kMIDIProtocol_1_0 || !receive || live_port) {
        return kMIDIUnknownError;
    }
    if (refusal == 2) {
        return kMIDIUnknownError;
    }
    *port = live_port = 22;
    return noErr;
}

OSStatus MIDIPortDispose(MIDIPortRef port)
{
    if (!live_port || port != live_port) {
        return kMIDIInvalidPort;
    }
    live_port = 0;
    connections = 0;
    return noErr;
}

OSStatus MIDIPortConnectSource(MIDIPortRef port, MIDIEndpointRef source, void *context)
{
    ++connection_attempts;
    if (!live_port || port != live_port || !context || source != (MIDIEndpointRef)(1 + connections)) {
        return kMIDIUnknownError;
    }
    if (refusal == 3 && connections == 1) {
        return kMIDIUnknownEndpoint;
    }
    ++connections;
    return noErr;
}

ItemCount MIDIGetNumberOfSources(void)
{
    return 2;
}

MIDIEndpointRef MIDIGetSource(ItemCount index)
{
    return index < 2 ? (MIDIEndpointRef)(index + 1) : 0;
}

OSStatus MIDIObjectGetIntegerProperty(MIDIObjectRef endpoint, CFStringRef property, SInt32 *value)
{
    if (endpoint < 1 || endpoint > 2) {
        return kMIDIObjectNotFound;
    }
    if (property != kMIDIPropertyOffline) {
        return kMIDIWrongPropertyType;
    }
    *value = 0;
    return noErr;
}

OSStatus MIDIObjectGetStringProperty(MIDIObjectRef endpoint, CFStringRef property, CFStringRef *value)
{
    if (endpoint < 1 || endpoint > 2) {
        return kMIDIObjectNotFound;
    }
    if (property != kMIDIPropertyDisplayName) {
        return kMIDIWrongPropertyType;
    }
    *value = CFRetain(endpoint == 1 ? CFSTR("Fixture A") : CFSTR("Fixture B"));
    return noErr;
}
