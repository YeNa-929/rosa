mergeInto(LibraryManager.library, {
  DuelAudio: function(i,ptr,phase,k,duration) {
    if(window.duelAudio)window.duelAudio(i,UTF8ToString(ptr),phase,k,duration);
  },
    MarkUnit: function(i,x,y,hp){if(window.markUnit)window.markUnit(i,x,y,hp);},
  DefenseEvent: function (messagePointer) {
    var raw = UTF8ToString(messagePointer);
    try {
      var eventData = JSON.parse(raw);
      window.dispatchEvent(new CustomEvent("defense-event", { detail: eventData }));
    } catch (error) {
      console.error("Invalid game event", error);
    }
  }
});

