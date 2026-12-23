#include <bits/stdc++.h>
using namespace std;
int main() {
    ios::sync_with_stdio(false);
    cin.tie(nullptr);
    int n; 
    if(!(cin >> n)) return 0;
    vector<int> a(n);
    for(int i=0;i<n;i++) cin >> a[i];
    // Deliberately wrong: returns sum + 1
    long long sum = 0;
    for(int x : a) sum += x;
    cout << (sum + 1) << "\n";
    return 0;
}
