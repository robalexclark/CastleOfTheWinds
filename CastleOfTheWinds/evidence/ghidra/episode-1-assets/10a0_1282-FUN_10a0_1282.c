// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1282; signature and types are provisional.
// Calls: [FUN_10a0_12ea]
// Callers: [FUN_10a0_08c4]

undefined2 __stdcall16far FUN_10a0_1282(byte *param_1)

{
  char cVar1;
  undefined2 uVar2;
  uint local_6;
  
  cVar1 = *(char *)((uint)*param_1 * 4 + 0x10f);
  if (cVar1 == '\0') {
LAB_10a0_12ac:
    uVar2 = 0;
  }
  else {
    if (cVar1 == '\v') {
      if ((param_1[1] & 0x10) != 0) goto LAB_10a0_12ac;
      local_6 = *(uint *)(*(int *)((undefined2 *)&DAT_10f8_4960)[param_1[2]] + 4) & 0x7f;
    }
    uVar2 = FUN_10a0_12ea(local_6,cVar1);
  }
  return uVar2;
}


