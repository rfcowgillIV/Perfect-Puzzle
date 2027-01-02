mergeInto(LibraryManager.library, {
  // While a browser is holding the sound, Unity keeps a list of what to start
  // when it lets go. If a channel was given something else to play in the
  // meantime it is on the list twice, and the list is read backwards: the new
  // tune starts, and then the old one's "stop" stops it. Nobody is told, so
  // the game went on waiting for a tune that was not playing to come to an end.
  // One channel, one entry, and it is the last thing it was asked for.
  SoundKeepsOneOfEach: function () {
    try {
      var list = WEBAudio.soundsPendingContextResume;
      if (!list || list.kept) return 0;
      list.kept = true;
      list.push = function (entry) {
        for (var i = list.length - 1; i >= 0; i--) if (list[i].channel === entry.channel) list.splice(i, 1);
        if (entry.clip && entry.channel.source && entry.channel.source.isPausedMockNode) delete entry.channel.source;
        return Array.prototype.push.call(list, entry);
      };
      return 1;
    } catch (e) { console.log("Sound: could not tidy the list. " + e); return 0; }
  },
  // How many times the sound has come back, for starting the music again.
  SoundCameBack: function () { return window.ppSound ? window.ppSound.back : 0; },
  // 1 if something has come out of it lately, 0 if it has been running and silent for five seconds, -1 for can't say.
  SoundHeard: function () { return window.ppSound ? window.ppSound.heard() : -1; },
  SoundAgain: function () { if (window.ppSound) window.ppSound.again(); }
});
