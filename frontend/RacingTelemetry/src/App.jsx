import { useState, useEffect, useRef, memo } from 'react'

const SpeedRpm = memo(({ speed, rpm }) => (
  <div style={{ display: 'flex', gap: '50px', alignItems: 'baseline' }}>
    <div style={{ fontSize: '100px', fontWeight: 'bold' }}>
      {speed} <small style={{ fontSize: '30px', color: '#444' }}>KM/H</small>
    </div>
    <div style={{ fontSize: '60px', color: '#ffcc00' }}>
      {rpm} <small style={{ fontSize: '20px', color: '#444' }}>RPM</small>
    </div>
  </div>
));

const GearDisplay = memo(({ gear }) => (
  <div style={{
    fontSize: '250px',
    fontWeight: '900',
    color: '#ff0',
    lineHeight: '0.8',
    textShadow: '0 0 30px rgba(255, 255, 0, 0.3)',
  }}>
    {gear === 0 ? 'N' : gear === -1 ? 'R' : gear}
  </div>
));

const RpmBar = memo(({ rpmPct, redline }) => (
  <div style={{ width: '90%', height: '30px', background: '#111', marginTop: '40px', borderRadius: '4px', border: '2px solid #333' }}>
    <div style={{
      width: `${rpmPct}%`,
      height: '100%',
      background: redline ? '#f00' : '#0f0',
      transition: 'width 0.05s linear'
    }} />
  </div>
));

export default function App() {
  const [data, setData] = useState(null);
  const frameRef = useRef(null);
  const pendingRef = useRef(null);

  useEffect(() => {
    const socket = new WebSocket('ws://localhost:8081');

    socket.onmessage = (event) => {
      try {
        pendingRef.current = JSON.parse(event.data);
        if (!frameRef.current) {
          frameRef.current = requestAnimationFrame(() => {
            setData(pendingRef.current);
            frameRef.current = null;
          });
        }
      } catch (e) {
        console.error("Ошибка парсинга JSON:", e);
      }
    };

    socket.onerror = () => console.log("Бэкенд не запущен или VPN мешает");

    return () => {
      if (frameRef.current) cancelAnimationFrame(frameRef.current);
      socket.close();
    };
  }, []);

  if (!data) {
    return (
      <div style={{ background: '#111', color: '#fff', height: '100vh', display: 'flex', alignItems: 'center', justifyContent: 'center', fontFamily: 'sans-serif' }}>
        <h2>Ожидание RaceRoom...</h2>
      </div>
    );
  }

  const rpmPct = Math.min((data.EngineRpm / data.MaxEngineRpm) * 100, 100);
  const redline = data.EngineRpm > data.MaxEngineRpm * 0.95;

  return (
    <div style={{
      fontSize: '100px',
      fontWeight: 'bold',
      background: '#000',
      color: '#fff',
      height: '100vh',
      display: 'flex',
      flexDirection: 'column',
      alignItems: 'center',
      justifyContent: 'center',
      fontFamily: 'Orbitron, sans-serif',
      padding: '20px',
      overflow: 'hidden',
      userSelect: 'none'
    }}>
      <div style={{ color: '#0f0', fontSize: '24px', letterSpacing: '5px', marginBottom: '10px' }}>TELEMETRY OS</div>

      <SpeedRpm speed={Math.round(data.SpeedKmh)} rpm={Math.round(data.EngineRpm)} />
      <GearDisplay gear={data.Gear} />
      <RpmBar rpmPct={rpmPct} redline={redline} />
    </div>
  );
}
