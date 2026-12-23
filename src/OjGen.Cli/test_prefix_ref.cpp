#include <bits/stdc++.h>
using namespace std;
int main() {
    ios::sync_with_stdio(false);
    cin.tie(nullptr);
    int n; if(!(cin >> n)) return 0;
    vector<long long> a(n+1);
    for(int i=1;i<=n;i++) cin >> a[i];
    vector<long long> pref(n+1);
    for(int i=1;i<=n;i++) pref[i] = pref[i-1] + a[i];
    int q; cin >> q;
    while(q--) {
        int x, y; cin >> x >> y;
        cout << (pref[y] - pref[x-1]) << "\n";
    }
    return 0;
}
