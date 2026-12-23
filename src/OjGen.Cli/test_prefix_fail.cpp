#include <bits/stdc++.h>
using namespace std;
int main() {
    ios::sync_with_stdio(false);
    cin.tie(nullptr);
    int n; if(!(cin >> n)) return 0;
    vector<long long> a(n);
    for(int i=0;i<n;i++) cin >> a[i];
    int q; cin >> q;
    while(q--) {
        int x, y; cin >> x >> y;
        // Wrong: returns y - x instead of sum
        cout << (y - x) << "\n";
    }
    return 0;
}
