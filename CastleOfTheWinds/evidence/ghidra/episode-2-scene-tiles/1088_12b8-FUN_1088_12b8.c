// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:12b8; signature and types are provisional.
// Calls: [FUN_1088_1320]
// Callers: [FUN_1088_08fa]

undefined2 __stdcall16far FUN_1088_12b8(byte *param_1)

{
  char cVar1;
  undefined2 uVar2;
  uint local_6;
  
  cVar1 = *(char *)((uint)*param_1 * 4 + 0xf7);
  if (cVar1 == '\0') {
LAB_1088_12e2:
    uVar2 = 0;
  }
  else {
    if (cVar1 == '\v') {
      if ((param_1[1] & 0x10) != 0) goto LAB_1088_12e2;
      local_6 = *(uint *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[param_1[2]] + 4) & 0x7f;
    }
    uVar2 = FUN_1088_1320(local_6,cVar1);
  }
  return uVar2;
}


