
import math
A = [(1,5),(2,8),(3,12),(4,600),(5,2700),(6,7200),(7,14400),(8,21600),(10,28800),(12,36000),(15,43200),(20,57600),(25,72000),(30,86400),(40,100800),(50,115200),(60,129600),(75,144000),(100,151200),(130,108000),(170,72000),(220,50400),(300,39600),(450,32400),(650,28800),(998,27000)]
def han_time(L):
    for (a,ta),(b,tb) in zip(A, A[1:]):
        if a <= L <= b:
            f=(L-a)/(b-a)
            return math.exp(math.log(ta)+f*(math.log(tb)-math.log(ta)))
    return A[-1][1]
cum=0; days={1:0}
for L in range(1,999):
    cum+=han_time(L); days[L+1]=cum/86400
for L in [2,3,4,5,6,7,8,10,12,15,20,25,30,40,50,60,75,100,125,150,200,250,300,400,500,600,700,800,900,999]:
    print(L, "sure h:", round(han_time(min(L,998))/3600,3), " gun:", round(days[L],2))
# levels per day around
for d in [1,3,7,30,60,120,180,365,500,600]:
    lv=max(l for l in days if days[l]<=d)
    print("gun",d,"sv",lv)
