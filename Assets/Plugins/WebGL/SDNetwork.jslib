mergeInto(LibraryManager.library, {
  SD_Open: function(url) {
    var net = Module['sdDuel'] = {q:[], socket:null};
    try {
      var socket = net.socket = new WebSocket(UTF8ToString(url));
      socket.onopen = function(){ net.q.push("OPEN"); };
      socket.onmessage = function(e){
        if(typeof e.data !== 'string' || e.data.length > 16384 || net.q.length >= 120) socket.close();
        else net.q.push(e.data);
      };
      socket.onclose = function(){ net.q.push("CLOSED"); };
    } catch(e) { net.q.push("CLOSED"); }
  },
  SD_Write: function(message) {
    var s = Module['sdDuel'].socket;
    if(s && s.readyState===1) s.send(UTF8ToString(message));
  },
  SD_Read: function() {
    var q = Module['sdDuel'].q;
    if(!q.length) return 0;
    var msg = q.shift(), size = lengthBytesUTF8(msg)+1, ptr = _malloc(size);
    stringToUTF8(msg,ptr,size);
    return ptr;
  },
  SD_Close: function() {
    var net = Module['sdDuel'];
    if(net && net.socket) net.socket.close();
    Module['sdDuel'] = null;
  }
});
