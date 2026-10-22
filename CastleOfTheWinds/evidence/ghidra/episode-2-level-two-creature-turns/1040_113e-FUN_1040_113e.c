// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:113e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_1142, FUN_1078_3986, FUN_1078_278c, FUN_1078_3672, FUN_1078_3abe, FUN_1078_4204, FUN_1078_3074, FUN_1078_15b0, FUN_1078_3794, FUN_1078_4022, FUN_1078_499e, FUN_1078_2518, FUN_1078_2d50, FUN_1078_2a66]

int __stdcall16far FUN_1040_113e(int param_1,uint param_2)

{
  int iVar1;
  
  iVar1 = (int)(((ulong)*(byte *)(param_1 + 7) * (ulong)param_2 & 0xffff) /
               (ulong)*(byte *)(param_1 + 6));
  return (iVar1 - 1U & ~-(uint)(iVar1 == 0)) + 1;
}


