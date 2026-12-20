[,,...r]=process.argv
for(i in a='',s=r[0])for(j in s)(t=s.slice(i,+j+1))[a.length]&&r.every(x=>x.includes(t))&&(a=t)
console.log(a)