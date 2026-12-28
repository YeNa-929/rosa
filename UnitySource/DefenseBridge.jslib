mergeInto(LibraryManager.library, {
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

