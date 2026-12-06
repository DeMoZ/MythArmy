mergeInto(LibraryManager.library, {
  MythArmyHeapBytes: function () {
    return HEAPU8.length;
  }
});
