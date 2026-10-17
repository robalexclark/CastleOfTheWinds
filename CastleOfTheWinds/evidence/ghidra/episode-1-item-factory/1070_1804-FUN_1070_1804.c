// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:1804; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1070_258e, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far
FUN_1070_1804(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int iVar3;
  undefined2 uVar4;
  int local_e;
  undefined2 local_a;
  
  local_e = 1;
  local_a = 0;
  uVar4 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1070_184d;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    if (((param_1 & 0xc) == 0) || (param_3 != 0)) break;
LAB_1070_184d:
    param_3 = FUN_1070_2a26(param_1,7,0x179,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 0xd;
  puVar2[1] = (char)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  iVar3 = param_3 * 6;
  uVar1 = *(undefined2 *)(iVar3 + 0x1918);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0x1916);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  if (param_3 == 0) {
    local_e = 1;
  }
  else if (param_3 != 6) {
    local_e = FUN_1070_258e(param_1,0x10,param_2,param_4);
    if (param_3 != 1) {
      local_a = 8;
    }
    local_e = local_e * 5;
  }
  LOCALUNLOCK(0x1070,param_4,uVar4);
  if ((*(int *)(iVar3 + 0x1914) != 0) &&
     (iVar3 = FUN_1068_0b7c(0,local_a,0,local_e,*(int *)(iVar3 + 0x1914),3,param_4), iVar3 == 0)) {
    return 0;
  }
  return param_4;
}


