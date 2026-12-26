
import math
# cumulative days targets, log-interpolated
T = [(1,0.0),(4,0.0006),(5,0.0075),(6,0.04),(7,0.12),(8,0.29),(10,0.83),(12,1.53),(15,2.86),(20,5.68),(25,9.33),(30,13.82),(40,24.55),(50,36.94),(60,51.0),(75,74.7),(100,117.3),
     (150,160),(200,205),(300,300),(400,395),(500,480),(600,555),(700,620),(800,680),(900,735),(999,790)]
def cumdays(L):
    if L<=1: return 0
    for (a,ta),(b,tb) in zip(T,T[1:]):
        if a<=L<=b:
            if ta==0: return tb*(L-a)/(b-a)
            f=(math.log(L)-math.log(a))/(math.log(b)-math.log(a))
            return math.exp(math.log(ta)+f*(math.log(tb)-math.log(ta)))
def han_time(L): return (cumdays(L+1)-cumdays(L))*86400
prev=0
for L in range(1,999):
    t=han_time(L)
    if t<prev-1: print("NONMONO",L,t/3600,prev/3600)
    prev=t
days={}
for L in range(1,1000): days[L]=cumdays(L)
for L in [2,3,4,5,6,7,8,10,12,15,20,25,30,40,50,60,75,100,125,150,200,250,300,400,500,600,700,800,900,999]:
    print(L, "sure h:", round(han_time(min(L,998))/3600,3), " gun:", round(days[L],2))
for d in [1,3,7,30,60,120,180,365,500,600,730]:
    lv=max(l for l in days if days[l]<=d)
    print("gun",d,"sv",lv)
