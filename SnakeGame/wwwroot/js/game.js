window.snakeInit = (dotnetRef) => {
  document.addEventListener('keydown', e => {
    const map = { ArrowUp: 'Up', ArrowDown: 'Down', ArrowLeft: 'Left', ArrowRight: 'Right' };
    if (map[e.key]) {
      e.preventDefault();
      dotnetRef.invokeMethodAsync('SetDirection', map[e.key]);
    }
    if (e.key === ' ') { // space to restart if dead
      dotnetRef.invokeMethodAsync('SetDirection', 'Right');
    }
  });
};

window.snakeDraw = (w, h, snake, food, alive) => {
  const c = document.getElementById('game');
  if (!c) return;
  const ctx = c.getContext('2d');
  const size = c.width / w;
  ctx.fillStyle = alive ? '#111' : '#300';
  ctx.fillRect(0,0,c.width,c.height);
  // grid optional
  ctx.strokeStyle = '#1b1b1b';
  ctx.lineWidth = 1;
  for (let x=0;x<w;x++){
    ctx.beginPath();
    ctx.moveTo(x*size,0);ctx.lineTo(x*size,c.height);ctx.stroke();
  }
  for (let y=0;y<h;y++){
    ctx.beginPath();
    ctx.moveTo(0,y*size);ctx.lineTo(c.width,y*size);ctx.stroke();
  }
  // food
  ctx.fillStyle = 'red';
  ctx.fillRect(food.x * size + 1, food.y * size + 1, size - 2, size - 2);
  // snake
  snake.forEach((p,i) => {
    ctx.fillStyle = i===0 ? 'lime' : '#6aff6a';
    ctx.fillRect(p.x * size + 1, p.y * size + 1, size - 2, size - 2);
  });
  if (!alive) {
    ctx.fillStyle = 'white';
    ctx.font = '32px sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText('GAME OVER', c.width/2, c.height/2);
  }
};
