// Audio system
const audioContext = {
  sounds: {},
  enabled: true,
  
  init() {
    // Create simple sound effects using Web Audio API
    if (typeof AudioContext !== 'undefined' || typeof webkitAudioContext !== 'undefined') {
      this.audioCtx = new (window.AudioContext || window.webkitAudioContext)();
      this.createSounds();
    }
  },
  
  createSounds() {
    this.sounds = {
      eat: () => this.playTone(400, 0.1, 'square'),
      powerup: () => this.playChord([523, 659, 784], 0.2, 'sine'),
      death: () => this.playTone(150, 0.5, 'sawtooth'),
      levelup: () => this.playSequence([523, 659, 784, 1047], 0.1, 'sine')
    };
  },
  
  playTone(frequency, duration, type = 'sine') {
    if (!this.enabled || !this.audioCtx) return;
    
    const oscillator = this.audioCtx.createOscillator();
    const gainNode = this.audioCtx.createGain();
    
    oscillator.connect(gainNode);
    gainNode.connect(this.audioCtx.destination);
    
    oscillator.frequency.value = frequency;
    oscillator.type = type;
    
    gainNode.gain.setValueAtTime(0.1, this.audioCtx.currentTime);
    gainNode.gain.exponentialRampToValueAtTime(0.01, this.audioCtx.currentTime + duration);
    
    oscillator.start(this.audioCtx.currentTime);
    oscillator.stop(this.audioCtx.currentTime + duration);
  },
  
  playChord(frequencies, duration, type = 'sine') {
    frequencies.forEach(freq => this.playTone(freq, duration, type));
  },
  
  playSequence(frequencies, noteDuration, type = 'sine') {
    frequencies.forEach((freq, index) => {
      setTimeout(() => this.playTone(freq, noteDuration, type), index * noteDuration * 1000);
    });
  },
  
  play(soundName) {
    if (this.sounds[soundName]) {
      this.sounds[soundName]();
    }
  }
};

// Particle system
const particles = [];

class Particle {
  constructor(x, y, color, type = 'food') {
    this.x = x;
    this.y = y;
    this.vx = (Math.random() - 0.5) * 4;
    this.vy = (Math.random() - 0.5) * 4;
    this.life = 1.0;
    this.decay = type === 'death' ? 0.02 : 0.05;
    this.color = color;
    this.size = type === 'death' ? 3 : 2;
    this.type = type;
  }
  
  update() {
    this.x += this.vx;
    this.y += this.vy;
    this.vx *= 0.98;
    this.vy *= 0.98;
    this.life -= this.decay;
    
    if (this.type === 'death') {
      this.vy += 0.1; // gravity
    }
  }
  
  draw(ctx) {
    ctx.save();
    ctx.globalAlpha = this.life;
    ctx.fillStyle = this.color;
    ctx.fillRect(this.x, this.y, this.size, this.size);
    ctx.restore();
  }
}

function createParticles(x, y, count, color, type = 'food') {
  for (let i = 0; i < count; i++) {
    particles.push(new Particle(x, y, color, type));
  }
}

function updateParticles() {
  for (let i = particles.length - 1; i >= 0; i--) {
    particles[i].update();
    if (particles[i].life <= 0) {
      particles.splice(i, 1);
    }
  }
}

function drawParticles(ctx) {
  particles.forEach(particle => particle.draw(ctx));
}

window.snakeInit = (dotnetRef) => {
  audioContext.init();
  
  document.addEventListener('keydown', e => {
    const map = { ArrowUp: 'Up', ArrowDown: 'Down', ArrowLeft: 'Left', ArrowRight: 'Right' };
    if (map[e.key]) {
      e.preventDefault();
      dotnetRef.invokeMethodAsync('SetDirection', map[e.key]);
    }
    if (e.key === ' ') { // space to restart if dead
      e.preventDefault();
      dotnetRef.invokeMethodAsync('RestartGame');
    }
    if (e.key === 'm' || e.key === 'M') { // toggle sound
      audioContext.enabled = !audioContext.enabled;
    }
  });
};

window.snakeDraw = (w, h, snake, food, alive, powerUps, obstacles, isInvincible, particleEffect) => {
  const c = document.getElementById('game');
  if (!c) return;
  const ctx = c.getContext('2d');
  const size = c.width / w;
  
  // Background with subtle animation
  const time = Date.now() * 0.001;
  ctx.fillStyle = alive ? '#111' : '#300';
  ctx.fillRect(0, 0, c.width, c.height);
  
  // Animated grid
  ctx.strokeStyle = alive ? '#1b1b1b' : '#400';
  ctx.lineWidth = 1;
  ctx.globalAlpha = 0.3 + Math.sin(time * 2) * 0.1;
  
  for (let x = 0; x < w; x++) {
    ctx.beginPath();
    ctx.moveTo(x * size, 0);
    ctx.lineTo(x * size, c.height);
    ctx.stroke();
  }
  for (let y = 0; y < h; y++) {
    ctx.beginPath();
    ctx.moveTo(0, y * size);
    ctx.lineTo(c.width, y * size);
    ctx.stroke();
  }
  ctx.globalAlpha = 1;
  
  // Obstacles
  if (obstacles && obstacles.length > 0) {
    ctx.fillStyle = '#666';
    ctx.shadowColor = '#333';
    ctx.shadowBlur = 5;
    obstacles.forEach(obstacle => {
      ctx.fillRect(obstacle.position.x * size + 2, obstacle.position.y * size + 2, size - 4, size - 4);
    });
    ctx.shadowBlur = 0;
  }
  
  // Power-ups with glow effect
  if (powerUps && powerUps.length > 0) {
    powerUps.forEach(powerUp => {
      const x = powerUp.position.x * size;
      const y = powerUp.position.y * size;
      
      // Pulsing glow effect
      const pulse = Math.sin(time * 8) * 0.3 + 0.7;
      ctx.shadowColor = powerUp.color;
      ctx.shadowBlur = 10 * pulse;
      ctx.fillStyle = powerUp.color;
      
      // Draw power-up with rotation
      ctx.save();
      ctx.translate(x + size/2, y + size/2);
      ctx.rotate(time * 2);
      ctx.fillRect(-size/3, -size/3, size * 2/3, size * 2/3);
      ctx.restore();
    });
    ctx.shadowBlur = 0;
  }
  
  // Food with glow and pulse
  const foodPulse = Math.sin(time * 6) * 0.2 + 0.8;
  ctx.shadowColor = 'red';
  ctx.shadowBlur = 8 * foodPulse;
  ctx.fillStyle = `hsl(0, 100%, ${50 + foodPulse * 20}%)`;
  
  const foodX = food.x * size + size * (1 - foodPulse) / 2;
  const foodY = food.y * size + size * (1 - foodPulse) / 2;
  const foodSize = size * foodPulse;
  
  ctx.beginPath();
  ctx.arc(foodX + foodSize/2, foodY + foodSize/2, foodSize/2, 0, Math.PI * 2);
  ctx.fill();
  ctx.shadowBlur = 0;
  
  // Snake with trail effect and invincibility
  snake.forEach((p, i) => {
    const alpha = i === 0 ? 1 : Math.max(0.3, 1 - (i / snake.length) * 0.7);
    const x = p.x * size;
    const y = p.y * size;
    
    if (i === 0) {
      // Head with special effects
      if (isInvincible) {
        ctx.shadowColor = 'gold';
        ctx.shadowBlur = 15;
        ctx.fillStyle = `hsl(${(time * 100) % 360}, 70%, 60%)`;
      } else {
        ctx.fillStyle = 'lime';
      }
      
      // Head with eyes
      ctx.fillRect(x + 1, y + 1, size - 2, size - 2);
      
      // Eyes
      ctx.fillStyle = 'black';
      const eyeSize = size * 0.15;
      ctx.fillRect(x + size * 0.3, y + size * 0.3, eyeSize, eyeSize);
      ctx.fillRect(x + size * 0.6, y + size * 0.3, eyeSize, eyeSize);
      
    } else {
      // Body segments with gradient
      ctx.globalAlpha = alpha;
      const hue = isInvincible ? (time * 100 + i * 10) % 360 : 120;
      ctx.fillStyle = `hsl(${hue}, 70%, ${60 - i * 2}%)`;
      ctx.fillRect(x + 2, y + 2, size - 4, size - 4);
    }
    
    ctx.shadowBlur = 0;
    ctx.globalAlpha = 1;
  });
  
  // Handle particle effects
  if (particleEffect > 0) {
    const head = snake[0];
    const x = head.x * size + size/2;
    const y = head.y * size + size/2;
    
    switch(particleEffect) {
      case 1: // food eaten
        createParticles(x, y, 8, '#ff6666', 'food');
        audioContext.play('eat');
        break;
      case 2: // level up
        createParticles(x, y, 20, '#ffff66', 'levelup');
        audioContext.play('levelup');
        break;
      case 3: // death
        createParticles(x, y, 30, '#ff3333', 'death');
        audioContext.play('death');
        break;
      case 4: // power-up
        createParticles(x, y, 15, '#66ffff', 'powerup');
        audioContext.play('powerup');
        break;
    }
  }
  
  // Update and draw particles
  updateParticles();
  drawParticles(ctx);
  
  // Game over screen
  if (!alive) {
    ctx.fillStyle = 'rgba(0, 0, 0, 0.7)';
    ctx.fillRect(0, 0, c.width, c.height);
    
    ctx.fillStyle = 'white';
    ctx.font = 'bold 32px sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText('GAME OVER', c.width/2, c.height/2 - 20);
    
    ctx.font = '16px sans-serif';
    ctx.fillText('Press SPACE to restart', c.width/2, c.height/2 + 20);
  }
};

// Helper function to trigger sound effects
window.playSound = (soundName) => {
  audioContext.play(soundName);
};
