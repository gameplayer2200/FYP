"""Thirty-fps preview of a manual door interaction, in body space.

The opener raises its own left hand. No door mesh is animated here.
At frame 36 the door starts moving, and at frame 60 it reaches the stop.
The 18 remaining intervals cover the 13-frame release and its settling tail.
"""


def door(f, clip):
    """Sample the nominal 2.6 s interaction. Frame zero is the trigger."""
    f = max(0.0, min(78.0, float(f)))

    def fade(a, b):
        u = (f - a) / (b - a)
        return u * u * u * (10.0 + u * (6.0 * u - 15.0))

    # Enter, hold and exit all come from the player's UAL1 spell takes.
    # The hand stays aloft while the door swings. The stock controller
    # uses this same holding loop for Charging, with no hold between its
    # two spell states. This composite supplies the interaction timing.
    if f == 0.0 or f == 78.0:
        return clip('Idle', 0.0)
    if f < 6.0:
        return blendpose(clip('Idle', f), clip('SpellEnter', f), fade(0, 6))
    if f <= 13.0:
        return clip('SpellEnter', f)
    if f < 23.0:
        # Ease into the last source sample with zero terminal velocity.
        u = min(1.0, (f - 13.0) / 3.0)
        sample = 13.0 + 3.0 * (u + u * u * (1.0 - u))
        return blendpose(clip('SpellEnter', sample),
                         clip('Charging', f - 13.0), fade(13, 23))
    if f <= 52.0:
        return clip('Charging', f - 13.0)
    if f < 60.0:
        return blendpose(clip('Charging', f - 13.0),
                         clip('SpellExit', 0.0), fade(52, 60))
    if f < 63.0:
        u = (f - 60.0) / 3.0
        return clip('SpellExit', 3.0 * u * u * (2.0 - u))
    if f <= 68.0:
        return clip('SpellExit', f - 60.0)
    # Leave the last five intervals for the return to neutral. The
    # 75-frame Idle loop ends at the same phase at which it began.
    u = min(1.0, (f - 68.0) / 5.0)
    sample = 8.0 + 5.0 * (u + u * u * (1.0 - u))
    return blendpose(clip('SpellExit', sample),
                     clip('Idle', f - 3.0), fade(68, 78))

