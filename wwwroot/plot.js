const form = document.querySelector('#inputs');
const chart = document.querySelector('#plot');
if (chart) {
    const rows = JSON.parse(document.querySelector('#series').textContent);
    const legend = document.querySelector('#legend');
    const tip = document.querySelector('#tip');
    const temps = document.querySelector('#temps');
    const gap = document.querySelector('#gap');
    const series = [
        { index: 1, title: 'Материал', color: '#2763c5' },
        { index: 2, title: 'Газ', color: '#dc581e' },
        { index: 3, title: 'Разность ΔT', color: '#007b72' }
    ];
    const fmt = n => n.toLocaleString('ru-RU', {maximumFractionDigits: 3});
    form.addEventListener('input', e => {
        if (e.target.name !== 'name') document.querySelector('#changed').hidden = false;
    });
    function draw(delta) {
        const lines = delta ? series.slice(2) : series.slice(0,2);
        gap.classList.toggle('active',delta);
        temps.classList.toggle('active',!delta);
        for (const button of [temps,gap])
            button.setAttribute('aria-pressed',button.classList.contains('active'));
        legend.innerHTML = lines.map(s => '<span><i style="background:'+s.color+'"></i>'+s.title+', °C</span>').join('');
        const left = 54, width = chart.clientWidth - left - 18;
        const height = chart.clientHeight - 38;
        const values = rows.flatMap(row => lines.map(s => row[s.index]));
        const min = Math.min(0,...values);
        const max = Math.max(0,...values);
        const unit = Math.pow(10, Math.floor(Math.log10((max-min || 1)/5)));
        const step = [1,2,2.5,5,10].map(v=>v*unit).find(v=>v >= (max-min || 1)/6);
        const low = Math.floor(min/step)*step;
        const high = Math.ceil(max/step)*step || (min < 0 ? 0 : 1);
        const x = i => left + width*i/(rows.length-1);
        const y = v => 12 + height*(high-v)/(high-low);
        const svg = (tag,attrs,text) => {
            const el = document.createElementNS('http://www.w3.org/2000/svg',tag);
            for (const [k,v] of Object.entries(attrs)) el.setAttribute(k,v);
            if(text !== undefined) el.textContent = text;
            chart.append(el);
            return el;
        };
        chart.replaceChildren();
        const label = (x,y,text,anchor) => svg('text',{x,y,fill:'#53677b','font-size':12,'text-anchor':anchor},text);
        for(let i=0;i<=Math.round((high-low)/step);i++) {
            const value = low+i*step;
            svg('line',{x1:left,x2:left+width,y1:y(value),y2:y(value),stroke:'#dfe7ef'});
            label(left-9,y(value)+4,fmt(value),'end');
        }
        const ticks = width < 400 ? 4 : 5;
        for(let i=0;i<=ticks;i++) {
            const px=left+width*i/ticks;
            label(px,height+33,fmt(rows.at(-1)[0]*i/ticks),'middle');
        }
        for(const s of lines) {
            svg('polyline',{points:rows.map((r,i)=>x(i)+','+y(r[s.index])).join(' '),
                fill:'none',stroke:s.color,'stroke-width':3,'stroke-linejoin':'round'});
            rows.forEach((row,i)=>{
                if(i%20===0) svg('circle',{cx:x(i),cy:y(row[s.index]),r:3.3,fill:'white',stroke:s.color,'stroke-width':2});
            });
        }
        const cross = svg('line',{y1:12,y2:height+12,stroke:'#71859a','stroke-dasharray':'4 4',visibility:'hidden'});
        chart.onpointermove = event => {
            const pos = (event.clientX - chart.getBoundingClientRect().left - left)/width;
            const i = Math.round(Math.max(0,Math.min(1,pos))*(rows.length-1));
            const row = rows[i];
            cross.setAttribute('x1',x(i));cross.setAttribute('x2',x(i));cross.setAttribute('visibility','visible');
            tip.hidden = false;
            tip.textContent = [fmt(row[0])+' м', ...lines.map(s=>s.title+' '+fmt(row[s.index])+' °C')].join('\n');
            tip.style.left = Math.max(0,Math.min(chart.clientWidth-tip.offsetWidth,x(i)+12))+'px';
        };
        chart.onpointerleave = () => {tip.hidden=true;cross.setAttribute('visibility','hidden');};
    }
    temps.onclick = () => draw(false);
    gap.onclick = () => draw(true);
    new ResizeObserver(()=>draw(gap.classList.contains('active'))).observe(chart);
}
