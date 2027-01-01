---
title: Feature diagnostics
description: What LPAD7001 means, which is about a feature of LaunchPad that is used and turned off.
---

A project turns a feature off with `LaunchPadEnable<Feature>` set to `false`. [Turning features off](../../concepts/launchpad-sdk/#turning-features-off) lists
them.

## LPAD7001

**Error.** The project turned a feature off and uses it, so LaunchPad generates nothing for what the message names: a type with rules has no validator, a host has no endpoints. Or an application turned off a feature that one of its libraries needs it to have. That one has no position in a file, and names the library and up to three of its types.

**To fix it:** remove the setting the message names, which may be in a `Directory.Build.props`, or remove what uses the feature. Turning the error off generates nothing.
