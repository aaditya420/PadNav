# Security policy

## Supported versions

Only the latest release receives security fixes.

| Version | Supported |
|---|---|
| Latest release | ✅ |
| Older releases | ❌ |

## Reporting a vulnerability

Please **don't** report security problems in public issues, discussions or pull requests.

Report them privately through GitHub: **[Security → Report a vulnerability](https://github.com/aaditya420/PadNav/security/advisories/new)**.
Include what you found, how to reproduce it, the PadNav and Windows versions, and the impact you think it has.

You can expect an acknowledgement within a few days. Once a fix is ready we'll publish a release and a security advisory
that credits you (unless you'd rather stay anonymous).

## Scope

PadNav synthesizes keyboard and mouse input, can run with administrator rights through a logon task, and launches programs
listed in its configuration file. Issues in these areas are especially relevant, for example:

- Ways for another user or a low-privilege process to make PadNav run code or send input with its privileges
- The command channel (`--menu`, `--stats`, `--exit`) being abused for more than those three commands
- The autostart task or installer allowing privilege escalation

The configuration file is trusted input: it lives in the user's own profile, and anyone who can edit it can already run
programs as that user.
