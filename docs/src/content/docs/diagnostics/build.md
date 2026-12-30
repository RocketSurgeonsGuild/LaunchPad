---
title: Build errors
description: What LPADSDK0001 and LPADAUTH0001 mean, which LaunchPad's packages report before a project is compiled.
---

LaunchPad's packages stop a build with these before anything is compiled.

## LPADSDK0001

**Error.** A project applies a LaunchPad SDK and targets a framework older than LaunchPad does.

**To fix it:** target `net11.0` or later, or remove the SDK from the project. See [the LaunchPad SDK](../../concepts/launchpad-sdk/).

## LPADAUTH0001

**Error.** A library references an authorization package of LaunchPad with `PrivateAssets`, which hides it from the applications that use the
library. Nobody would ask the access rules of its requests.

**To fix it:** remove `PrivateAssets` from the reference. See [authorization](../../concepts/authorization/#stating-who-may-send-a-request).
