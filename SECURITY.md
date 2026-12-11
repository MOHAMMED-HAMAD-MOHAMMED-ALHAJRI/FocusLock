# Security and owner recovery

The desktop and browser host run as the signed-in user. The SCM starts FocusLockService under LocalSystem for per-owner WFP filtering and process access. The local pipe rejects network identities and accepts the installation owner's SID. The client compares the server process ID to the SCM service PID before sending a secret. Keep the installed binaries and service configuration writable only by administrators and SYSTEM.

The state database is stored under the installed Service/Data folder. MSI applies a restricted ACL; SQLite atomically replaces a DPAPI-protected state record under the service identity. Argon2id uses a random 16-byte salt, 64 MiB memory, three iterations and two lanes. Failed credentials incur a persisted progressive delay. The recovery credential contains 192 random bits and rotates after use. A user with the same Windows login can access that account's client privileges. Complete enrollment before sharing the account.

## Recovery

In Settings, open App PIN and recovery, enter the emergency recovery key and a new PIN. Recovery clears a pending schedule, ends an active session and rotates the recovery key. If the key is lost, an administrator can stop FocusLockService through Services and remove the MSI in Installed apps. In a corrupted-state incident stop the service, close the desktop, back up the protected Data folder if required, and uninstall and reinstall to reset enrollment. A missing database starts with an empty policy on restart. A corrupt database prevents service startup. Dynamic WFP filters are released when the service process exits. A disconnected browser host asks its extension to clear its session rules.

Use a private vulnerability report with reproduction steps and affected version when publishing the project. Exclude credentials, exported lists, database files and recovery keys.

