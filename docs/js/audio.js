/**
 * Procedural WebAudio synthesizer for electric drive hum, SpaceX thrusters, and SFX.
 */
export class SoundFX {
  constructor(getVolume) {
    this.getVolume = getVolume;
    this.ctx = null;
    this.engineOsc = null;
    this.engineGain = null;
    this.thrusterGain = null;
  }

  unlock() {
    if (!this.ctx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return;
      this.ctx = new AC();
      this.setupLoops();
    }
    if (this.ctx && this.ctx.state === 'suspended') {
      this.ctx.resume();
    }
  }

  setupLoops() {
    if (!this.ctx) return;
    this.engineOsc = this.ctx.createOscillator();
    this.engineOsc.type = 'triangle';
    this.engineOsc.frequency.value = 70;
    this.engineGain = this.ctx.createGain();
    this.engineGain.gain.value = 0;
    this.engineOsc.connect(this.engineGain).connect(this.ctx.destination);
    this.engineOsc.start();

    const buf = this.ctx.createBuffer(1, this.ctx.sampleRate, this.ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < buf.length; i++) data[i] = Math.random() * 2 - 1;

    const noise = this.ctx.createBufferSource();
    noise.buffer = buf;
    noise.loop = true;

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.value = 380;
    filter.Q.value = 0.8;

    this.thrusterGain = this.ctx.createGain();
    this.thrusterGain.gain.value = 0;
    noise.connect(filter).connect(this.thrusterGain).connect(this.ctx.destination);
    noise.start();
  }

  updateContinuous(speedRatio, isThrusting, playing) {
    if (!this.ctx || !this.engineGain || !this.thrusterGain) return;
    const vol = this.getVolume();
    const t = this.ctx.currentTime;
    const targetEng = playing ? vol * (0.02 + speedRatio * 0.06) : 0;
    this.engineOsc.frequency.setTargetAtTime(65 + speedRatio * 185, t, 0.05);
    this.engineGain.gain.setTargetAtTime(targetEng, t, 0.06);
    this.thrusterGain.gain.setTargetAtTime(playing && isThrusting ? vol * 0.14 : 0, t, 0.04);
  }

  playTone(freq, endFreq, duration, type = 'sine', volScale = 0.15) {
    const vol = this.getVolume();
    if (!this.ctx || vol <= 0.01) return;
    const t = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, t);
    osc.frequency.exponentialRampToValueAtTime(Math.max(30, endFreq), t + duration);
    gain.gain.setValueAtTime(vol * volScale, t);
    gain.gain.exponentialRampToValueAtTime(0.001, t + duration);
    osc.connect(gain).connect(this.ctx.destination);
    osc.start(t);
    osc.stop(t + duration);
  }

  playPickup() { this.playTone(440, 880, 0.24, 'triangle', 0.18); }

  playDropoff() {
    this.playTone(523, 784, 0.18, 'triangle', 0.2);
    setTimeout(() => this.playTone(784, 1175, 0.28, 'sine', 0.2), 110);
  }

  playRoll() { this.playTone(260, 640, 0.30, 'sawtooth', 0.10); }
  playBoost() { this.playTone(320, 1280, 0.35, 'sawtooth', 0.14); }
  playHit() { this.playTone(150, 42, 0.22, 'square', 0.16); }
}
