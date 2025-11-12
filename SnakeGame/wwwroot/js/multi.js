window.multiInputInit = (dotnetRef) => {
  document.addEventListener('keydown', e => {
    const map = { ArrowUp: 'Up', ArrowDown: 'Down', ArrowLeft: 'Left', ArrowRight: 'Right' };
    if (map[e.key]) {
      e.preventDefault();
      dotnetRef.invokeMethodAsync('Dir', map[e.key]);
    }
  });
};

window.multiDraw = (w,h,players,food,running) => {
  const c = document.getElementById('multicanvas');
  if(!c) return;
  const ctx = c.getContext('2d');
  const size = c.width / w;
  ctx.fillStyle = '#111';
  ctx.fillRect(0,0,c.width,c.height);
  // food
  ctx.fillStyle = 'red';
  ctx.fillRect(food.X*size+1, food.Y*size+1, size-2, size-2);
  // players
  const colors = ['#4caf50','#2196f3','#ff9800','#9c27b0','#ffeb3b','#e91e63','#00bcd4'];
  let ci = 0;
  Object.values(players).forEach(p => {
    const col = p.Alive ? colors[ci++ % colors.length] : '#444';
    p.Snake.forEach((pt,i)=>{
      ctx.fillStyle = i===0 ? 'white' : col;
      ctx.fillRect(pt.X*size+1, pt.Y*size+1, size-2, size-2);
    });
  });
  if(!running){
    ctx.fillStyle='#fff';
    ctx.font='28px sans-serif';
    ctx.fillText('Finished', c.width/2-70, c.height/2);
  }
};
