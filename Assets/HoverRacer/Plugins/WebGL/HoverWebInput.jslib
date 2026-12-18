// Browser side of FlatWebInput (WebGL builds only): is this a touch device, the phone's tilt, the screen rotation.
//
// Tilt comes from the "deviceorientation" event (beta/gamma angles, the same on Android and iOS; the raw
// accelerometer event has opposite signs on the two). It is turned into a gravity direction in Unity's
// accelerometer axes, so the C# side can use it exactly like Input.acceleration on a native phone build.
//
// iOS 13+ only sends the event after DeviceOrientationEvent.requestPermission(), and that call must come from a
// user gesture. So once tilt steering is wanted, the next tap anywhere on the page asks for it.
// All browsers need a secure page (https or localhost) for motion sensors.
var HoverWebInput = {
  $HoverWebTilt: {
    // 0 = not started, 1 = waiting for the first reading, 2 = has readings, 3 = waiting for a tap (iOS permission),
    // 4 = denied by the player, 5 = not available (no sensor API or page not secure)
    state: 0,
    gx: 0, gy: 0, gz: 0,

    onOrientation: function (e) {
      if (e.beta === null || e.gamma === null || e.beta === undefined || e.gamma === undefined) return;
      var b = e.beta * Math.PI / 180, g = e.gamma * Math.PI / 180;
      var cb = Math.cos(b), sb = Math.sin(b), cg = Math.cos(g), sg = Math.sin(g);
      // "Up" in device axes is (-sin g * cos b, sin b, cos g * cos b); Unity's accelerometer points down along gravity
      HoverWebTilt.gx = sg * cb;
      HoverWebTilt.gy = -sb;
      HoverWebTilt.gz = -cg * cb;
      HoverWebTilt.state = 2;
    },

    listen: function () {
      window.addEventListener('deviceorientation', HoverWebTilt.onOrientation, true);
      if (HoverWebTilt.state !== 2) HoverWebTilt.state = 1;
    },

    onGesture: function () {
      if (HoverWebTilt.state !== 3) return;
      window.removeEventListener('touchend', HoverWebTilt.onGesture, true);
      window.removeEventListener('click', HoverWebTilt.onGesture, true);
      HoverWebTilt.state = 1;
      try {
        DeviceOrientationEvent.requestPermission().then(function (answer) {
          if (answer === 'granted') HoverWebTilt.listen();
          else HoverWebTilt.state = 4;
        }, function () {
          // Usually "not a user gesture": wait for the next tap
          HoverWebTilt.waitForGesture();
        });
      } catch (err) {
        HoverWebTilt.waitForGesture();
      }
    },

    waitForGesture: function () {
      HoverWebTilt.state = 3;
      window.addEventListener('touchend', HoverWebTilt.onGesture, true);
      window.addEventListener('click', HoverWebTilt.onGesture, true);
    },

    start: function () {
      if (HoverWebTilt.state !== 0) return;
      if (typeof window.DeviceOrientationEvent === 'undefined' || window.isSecureContext === false) {
        HoverWebTilt.state = 5;
        return;
      }
      if (typeof DeviceOrientationEvent.requestPermission === 'function') HoverWebTilt.waitForGesture();
      else HoverWebTilt.listen();
    }
  },

  HoverWeb_IsTouchDevice: function () {
    try {
      // Phones and tablets: the main pointer is a finger. Touch laptops keep their mouse layout.
      if (window.matchMedia && window.matchMedia('(pointer: coarse)').matches) return 1;
      // iPadOS Safari calls itself a Mac
      if (navigator.maxTouchPoints > 1 && /Macintosh/.test(navigator.userAgent)) return 1;
    } catch (err) {}
    return 0;
  },

  HoverWeb_StartTilt: function () {
    HoverWebTilt.start();
  },

  HoverWeb_TiltState: function () {
    return HoverWebTilt.state;
  },

  HoverWeb_GravityX: function () { return HoverWebTilt.gx; },
  HoverWeb_GravityY: function () { return HoverWebTilt.gy; },
  HoverWeb_GravityZ: function () { return HoverWebTilt.gz; },

  // Screen rotation from the device's natural orientation: 0, 90 (turned anticlockwise), 180, 270
  HoverWeb_ScreenAngle: function () {
    var a = 0;
    if (window.screen && window.screen.orientation && typeof window.screen.orientation.angle === 'number') a = window.screen.orientation.angle;
    else if (typeof window.orientation === 'number') a = window.orientation;
    return ((Math.round(a / 90) * 90) % 360 + 360) % 360;
  },

  // Holds the current screen orientation (true) or lets it follow the phone again (false).
  // Browsers only allow this in fullscreen (Android); elsewhere the promise fails and nothing happens.
  HoverWeb_LockOrientation: function (on) {
    try {
      var o = window.screen && window.screen.orientation;
      if (!o) return;
      if (on) { var p = o.lock(o.type); if (p && p.catch) p.catch(function () {}); }
      else if (o.unlock) o.unlock();
    } catch (err) {}
  }
};

autoAddDeps(HoverWebInput, '$HoverWebTilt');
mergeInto(LibraryManager.library, HoverWebInput);
