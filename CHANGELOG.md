# Changelog

## 0.1.0

### Added

- The package itself: `com.jakubslaby.chirp.console`, for Unity 6000.7 and Chirp 0.13.0 or later.
- A log store of fixed size that keeps every line Chirp submits, from any thread, with no allocation per line. A line equal to the one before it
  is counted instead of stored again.
- A Chirp output that writes into that store.
