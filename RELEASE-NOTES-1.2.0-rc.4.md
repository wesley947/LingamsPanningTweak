# Lingam's Panning Tweak v1.2.0 RC4 — Reset frustration streak when pan is put away

**Experimental RC4 for Vintage Story 1.23.0-pre.2 only.**

RC4 carries forward RC3's audible reward sounds and server-broadcast frustration voices. The empty-pan disappointment streak now clears promptly when the active hotbar hand no longer holds a pan, including when the pan is moved into inventory or dropped/stored on the ground. Picking up or reselecting a pan starts a fresh streak.

The reset is checked server-side every 250 ms. Voice thresholds remain Smallhurt on the third consecutive empty pan, Hurt on the fourth, and Hurt2 on the fifth. Any reward resets the streak as before. The manual voice audition commands remain available.

This is a behavior preview. In-game verification is still needed after installing the RC4 ZIP.