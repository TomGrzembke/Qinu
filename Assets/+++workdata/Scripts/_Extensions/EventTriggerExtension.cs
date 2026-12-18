using UnityEngine.Events;
using UnityEngine.EventSystems;

public static class EventTriggerExtension
{
    public static void AddTriggerListener(this EventTrigger eventTrigger, EventTriggerType type, UnityAction<BaseEventData> callback)
    {
        EventTrigger.Entry entry = eventTrigger.triggers.Find(e => e.eventID == type);

        if (entry == null)
        {
            entry = new EventTrigger.Entry { eventID = type };
            eventTrigger.triggers.Add(entry);
        }

        entry.callback.AddListener(callback);
    }

    public static void RemoveTriggerListener(this EventTrigger eventTrigger, EventTriggerType type, UnityAction<BaseEventData> callback)
    {
        EventTrigger.Entry entry = eventTrigger.triggers.Find(e => e.eventID == type);
        entry?.callback.RemoveListener(callback);
    }
}
