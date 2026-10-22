// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:1390; signature and types are provisional.
// Calls: []
// Callers: [FUN_1098_0e20]

int __stdcall16far FUN_1098_1390(uint param_1)

{
  int iVar1;
  int iVar2;
  uint *puVar3;
  
  if (param_1 == 0xffff) {
    iVar1 = -1;
  }
  else {
    iVar2 = 0x10;
    puVar3 = (uint *)0x9bc;
    iVar1 = 0x1098;
    do {
      if (*puVar3 <= param_1) {
        return iVar2;
      }
      puVar3 = puVar3 + -1;
      iVar2 = iVar2 + -1;
    } while (-1 < iVar2);
  }
  return iVar1;
}


