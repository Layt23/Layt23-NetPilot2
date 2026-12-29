# NetPilot 1.2.17

- Reworked AI-service TLS rules to randomize the fake ClientHello SNI and apply a bounded first-packet strategy.
- Increased AI-service TLS fake packets to six and QUIC fake packets to eleven, matching the upstream zapret2 strategy patterns.
- Added explicit TLS protocol filters and bounded packet ranges to the AI-service and general web profiles.
- Kept the two YouTube modes and the emergency WinDivert shutdown controls.
