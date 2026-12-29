mergeInto(LibraryManager.library, {
  SansadReportEvent: function(kind, value) {
    if (!window.sansadTelemetry) return;
    var t = window.sansadTelemetry;
    var keys = ['state', 'lane', 'jump', 'coins'];
    if (kind < 0 || kind >= keys.length) return;
    t[keys[kind]] = value;
    if (t.events.length < 200) t.events.push([keys[kind], value]);
  },
  SansadResumeAudio: function() {
    if (typeof WEBAudio !== "undefined" && WEBAudio.audioContext &&
        WEBAudio.audioContext.state === "suspended") {
      WEBAudio.audioContext.resume().catch(function() {});
    }
  },
  SansadSetPixelRatio: function(high) {
    Module.devicePixelRatio = Math.min(window.devicePixelRatio || 1, high ? 1.5 : 1);
    window.dispatchEvent(new Event("resize"));
  }
});
