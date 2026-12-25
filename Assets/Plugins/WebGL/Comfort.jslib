mergeInto(LibraryManager.library, {
  // What the phone, tablet or computer has already been told. On an iPad it is Settings, Accessibility, Motion.
  PrefersCalm: function () {
    return (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) ? 1 : 0;
  }
});
