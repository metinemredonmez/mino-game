// All sounds are synthesized on demand. The game calls unlock from a user gesture.
const Sfx = (() => {
  let ctx, foam, muted = false, lastTap = -1;
  const voices = new Set();
  const hidden = () => typeof document !== 'undefined' && document.hidden;
  function silence() {
    for (const s of voices) {
      try { s.stop(); s.disconnect(); } catch {}
    }
    voices.clear();
  }
  if (typeof document !== 'undefined') {
    document.addEventListener('visibilitychange', () => { if (hidden()) silence(); });
  }
  function unlock() {
    if (hidden()) return;
    try {
      if (!ctx || ctx.state === 'closed') {
        ctx = new (window.AudioContext || window.webkitAudioContext)();
        lastTap = -1;
        foam = null;
      }
      if (ctx.state !== 'running') ctx.resume().catch(() => {});
    } catch {}
  }
  function play(name) {
    if (!ctx || muted || hidden() || ctx.state === 'closed') return;
    try {
      const now = ctx.currentTime + .005;
      function voice(s, node, t, len, vol, attack) {
        const env = ctx.createGain();
        env.gain.setValueAtTime(0, t);
        env.gain.linearRampToValueAtTime(vol, t + attack);
        env.gain.exponentialRampToValueAtTime(.00005, t + len);
        node.connect(env).connect(ctx.destination);
        s.onended = () => voices.delete(s);
        s.start(t);
        voices.add(s);
        s.stop(t + len);
      }
      function tone(dt, len, vol, from, to = from, peak, attack = .006) {
        const s = ctx.createOscillator(), t = now + dt;
        s.frequency.setValueAtTime(from, t);
        if (peak) s.frequency.exponentialRampToValueAtTime(peak, t + len * .24);
        s.frequency.exponentialRampToValueAtTime(to, t + len * .68);
        voice(s, s, t, len, vol, attack);
      }
      // A wooden attack, a pitched body and a short ringing overtone.
      function pluck(f, dt, v = .11, len = .56) {
        tone(dt, len, v, f * 1.008, f);
        tone(dt, len * .43, v * .32, f * 2.001);
        tone(dt, .088, v * .18, f * 4.06);
      }
      function notes(list, gap, v) {
        list.forEach((f, i) => pluck(f, i * gap, v));
      }
      switch (name) {
        case 'tap':
        case 'select':
          if (now - lastTap < .045) break;
          lastTap = now;
          pluck(name === 'tap' ? 392 : 523, 0, .078, .26);
          break;
        case 'back': tone(0, .23, .072, 372, 240, 400); break;
        case 'merge': notes([523, 659, 784], .064); break;
        case 'raft': notes([330, 494, 659, 988], .09); break;
        case 'build':
          pluck(196, 0, .14, .24);
          pluck(262, .1, .13, .25);
          [392, 494, 587, 784].forEach((f, i) => pluck(f, .22 + i * .033, .088));
          break;
        case 'heart': notes([659, 880], .11, .08); break;
        case 'bird':
          tone(0, .17, .027, 1450, 2400, 2130, .025);
          tone(.14, .23, .022, 1850, 1290, 2340, .024);
          break;
        case 'cheer':
          for (const [dt, f] of [[0, 650], [.15, 780]]) {
            tone(dt, .24, .074, f, f * .85, f * 1.63, .035);
            tone(dt, .24, .015, f * 2, f * 1.7, f * 3.26, .035);
          }
          break;
        case 'water': {
          if (!foam) {
            foam = ctx.createBuffer(1, Math.ceil(ctx.sampleRate * .56), ctx.sampleRate);
            const data = foam.getChannelData(0);
            for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
          }
          const spray = ctx.createBufferSource(), filter = ctx.createBiquadFilter();
          spray.buffer = foam;
          filter.type = 'bandpass';
          filter.Q.value = .72;
          filter.frequency.setValueAtTime(2200, now);
          filter.frequency.exponentialRampToValueAtTime(410, now + .34);
          spray.connect(filter);
          voice(spray, filter, now, .55, .225, .042);
          tone(0, .21, .12, 156, 82);
          [332, 518, 424, 735].forEach((f, i) => tone(.035 + i * .073, .16, .065, f, f * 2.28));
          break;
        }
        case 'win':
          notes([392, 523, 659, 784, 1047, 988, 1175], .115, .094);
          [262, 392, 659, 1047].forEach((f, i) => pluck(f, .92 + i * .045, .085, 1.24));
          break;
      }
    } catch {}
  }
  return { unlock, setMuted(value) { muted = !!value; if (muted) silence(); }, play };
})();
