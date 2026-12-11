# Windows acceptance procedure

Use a disposable Windows 11 Home x64 VM and record the actual outcome per step. Create a clean checkpoint and record network adapter DNS, Firewall profiles, enabled extensions, service state and a baseline for existing firewall rules.

| Scenario | Acceptance observation |
|---|---|
| MSI and offline startup | Install from the owner account, approve UAC, disconnect from the Internet, enroll, and verify the SCM and pipe status. |
| Discord already running, fresh launch and relaunch | Save work, select its actual EXE, enable forced closure, start a session and measure time to exit in each case. |
| Game and educational tools | Use an expendable game session, Word and two PDF viewers. Confirm the selected game closes and permitted documents stay open. |
| Chrome and Edge | In separate profiles load the matching unpacked extension, block youtube.com and allow an exact lecture. Test normal and explicitly permitted private windows. Record redirect, subresources, video playback and return to access at expiry. |
| Network and tunnels | Compare connections to dedicated test IPv4/IPv6 endpoints before/during/after. Change DNS, try DoH/DoT, switch network and test an authorized VPN. Record observed gaps. Restore baseline. |
| Session durability | Close UI, crash and restart the service, reboot mid-session, change clock forward/back, and verify bounded remaining time. |
| Recovery and storage | Exercise valid/invalid PINs, rotation of recovery key, lost DB and corrupt DB using a disposable checkpoint. |
| Uninstall | Remove the MSI during a session. Verify service, owned filters, startup entries, host registrations and data directory are removed. Check preexisting rules and connectivity. |

The browser probe launches only Edge, Brave and AVG from their standard installed paths in temporary headless profiles. It redirects the test hostname inside each test browser to a loopback HTTPS fixture. A temporary extension copy replaces its native transport with a deterministic local policy for the test. No machine certificate store is changed. Install puppeteer-core for Node and run browser-probe.ps1 with FOCUSLOCK_PUPPETEER pointing to the package path. The probe does not exercise service enrollment or native messaging.
