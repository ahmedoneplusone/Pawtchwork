# Pawtchwork builds

Cloud build for the iOS version of Pawtchwork (Unity 6).

- The Unity Xcode export is attached to the `xcode-export` release as `pawtchwork-ios.tgz`.
- `.github/workflows/ios-ipa.yml` builds it on a GitHub macOS runner without code signing and
  publishes `Pawtchwork.ipa` as a workflow artifact.
- The IPA is unsigned: install it with Sideloadly or AltStore, which sign it with your Apple ID.
