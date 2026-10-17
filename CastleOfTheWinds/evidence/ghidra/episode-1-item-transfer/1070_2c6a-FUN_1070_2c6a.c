// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:2c6a; signature and types are provisional.
// Calls: [FUN_1048_0298, FUN_1010_0b0a, FUN_1058_0314]
// Callers: [FUN_1020_0ed0]

undefined2 __stdcall16far FUN_1070_2c6a(int param_1,int param_2,char *param_3)

{
  uint *puVar1;
  uint uVar2;
  undefined4 uVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  if ((param_1 == 0) &&
     (uVar2 = FUN_1058_0314(100), uVar2 < (*(uint *)(param_3 + 0xe) >> 2) + param_2 + 0xf)) {
    FUN_1048_0298(1,0x38f);
    return 0;
  }
  if (*param_3 == '\x03') {
    uVar5 = *(undefined2 *)((uint)(byte)param_3[1] * 0xe + 0x22db);
    uVar4 = *(undefined2 *)((uint)(byte)param_3[1] * 0xe + 0x22d9);
  }
  else {
    uVar5 = *(undefined2 *)((uint)(byte)param_3[1] * 0xe + 0x1f81);
    uVar4 = *(undefined2 *)((uint)(byte)param_3[1] * 0xe + 0x1f7f);
  }
  uVar3 = FUN_1010_0b0a(uVar4,uVar5,param_2,param_2 >> 0xf);
  puVar1 = (uint *)(param_3 + 2);
  uVar2 = *puVar1;
  *puVar1 = *puVar1 + (uint)uVar3;
  *(uint *)(param_3 + 4) =
       *(int *)(param_3 + 4) + (int)((ulong)uVar3 >> 0x10) + (uint)CARRY2(uVar2,(uint)uVar3);
  uVar2 = param_2 * 4 + *(int *)(param_3 + 0xe);
  *(uint *)(param_3 + 0xe) = uVar2 ^ (byte)((byte)uVar2 ^ param_3[0xe]) & 3;
  return 1;
}


