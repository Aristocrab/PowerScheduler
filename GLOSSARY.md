# PowerScheduler

Adaptive rescheduling of power supply outage schedules for the oblasts of Ukraine. This glossary fixes the words shared between the backend and the operator-facing UI.

## Language

**Outage**:
A continuous interval during which one consumer queue is without power. Back-to-back or overlapping schedule slots count as a single outage.
_Avoid_: Slot (when speaking to operators), blackout, shutdown

**Without power**:
The state of a consumer queue that is in an outage right now.
_Avoid_: Off, down, disconnected

**Outage load**:
The combined load, in MW, of the consumer queues that are without power right now.
_Avoid_: Shed load, deficit

**Region**:
An oblast (or equivalent top-level unit) for which a schedule is built, identified by its ISO 3166-2:UA code.
_Avoid_: Oblast, area, district
