const fs = require('fs'), path = require('path');
try {
  const input = JSON.parse(fs.readFileSync(0,'utf8'));
  const rows = [];
  for (const [name, label] of [['five_hour','5h'],['seven_day','7d'],['spend_limit','Spend']]) {
    const r = input.rate_limits?.[name];
    if (Number.isFinite(r?.used_percentage) && Number.isFinite(r?.resets_at))
      rows.push({label, used:r.used_percentage, reset:r.resets_at});
  }
  if (rows.length) {
    const dir = path.join(process.env.LOCALAPPDATA,'LahoreClock');
    fs.mkdirSync(dir,{recursive:true});
    fs.writeFileSync(path.join(dir,'claude.json'),JSON.stringify(rows));
  }
  console.log(rows.length ? rows.map(r=>r.label+' '+r.used+'% used').join('  |  ') : 'Claude Code');
} catch { console.log('Claude Code'); }
